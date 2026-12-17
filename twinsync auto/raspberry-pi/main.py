
import json
import socket
import numpy as np

# UDP endpoints
UNITY_HOST, UNITY_PORT = "host.docker.internal", 6000
ESP32_HOST, ESP32_PORT = "0.0.0.0", 5000

# Adaptive Kalman settings
MEASUREMENT_R = 1.0
BASE_PROCESS_Q = 0.05
ADAPTIVE_Q_MIN, ADAPTIVE_Q_MAX = 0.005, 5.0
INNOVATION_THRESHOLD = 2.0
INNOVATION_SMOOTHING = 0.25

MIN_DT, MAX_DT, DEFAULT_DT = 1e-5, 1.0, 0.02

# UDP sockets
unity_sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
esp32_sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
esp32_sock.bind((ESP32_HOST, ESP32_PORT))
esp32_sock.settimeout(1.0)

# Independent filters for four joint angles
angle_x = np.zeros(4)
angle_P = np.ones(4)
angle_initialized = np.zeros(4, dtype=bool)
angle_innovation_score = np.zeros(4)
angle_q_factor = np.ones(4)

# Independent filters for four joint velocities
velocity_x = np.zeros(4)
velocity_P = np.ones(4)
velocity_initialized = np.zeros(4, dtype=bool)
velocity_innovation_score = np.zeros(4)
velocity_q_factor = np.ones(4)

previous_raw_angles = None
previous_timestamp = None
running = True


def validate_packet(data, last_timestamp):
    
    try:
        # Basic size check
        if not data or len(data) > 4096:
            raise ValueError("Empty packet or packet too large")

        # Decode and parse JSON
        packet = json.loads(data.decode("utf-8"))

        if not isinstance(packet, dict):
            raise ValueError("Packet must be a JSON object")

        required = (
            "timestamp", "j1", "j2", "j3", "j4", "gripper"
        )

        missing = [key for key in required if key not in packet]
        if missing:
            raise ValueError(
                f"Missing required fields: {', '.join(missing)}"
            )

        # Reject booleans and non-numeric values for numeric fields
        numeric_fields = ("timestamp", "j1", "j2", "j3", "j4")

        for key in numeric_fields:
            value = packet[key]

            if isinstance(value, bool) or not isinstance(
                value, (int, float)
            ):
                raise ValueError(f"{key} must be numeric")

            if not np.isfinite(value):
                raise ValueError(f"{key} is NaN or infinity")

        timestamp = float(packet["timestamp"])

        # Packet ordering and duplicate detection
        if last_timestamp is not None:
            if timestamp <= last_timestamp:
                raise ValueError(
                    "Duplicate or out-of-order timestamp"
                )

            dt = timestamp - last_timestamp

            # Reject implausibly large timestamp gaps.
            # This is a policy check, not proof of corruption.
            if dt > MAX_DT:
                raise ValueError(
                    f"Timestamp gap too large: {dt:.6f} seconds"
                )

        # Check joint values are within plausible limits.
        # Adjust these limits to match the actual robot and units.
        joints = [float(packet[f"j{i}"]) for i in range(1, 5)]

        JOINT_MIN, JOINT_MAX = -360.0, 360.0

        for i, angle in enumerate(joints, start=1):
            if not JOINT_MIN <= angle <= JOINT_MAX:
                raise ValueError(
                    f"j{i} outside configured angle limits: {angle}"
                )

        # Check gripper field
        gripper = packet["gripper"]

        if not isinstance(
            gripper, (str, int, float, bool, type(None))
        ):
            raise ValueError("Invalid gripper value")

        if isinstance(gripper, float) and not np.isfinite(gripper):
            raise ValueError("Gripper value is not finite")

        return packet, None

    except (
        UnicodeDecodeError,
        json.JSONDecodeError,
        ValueError,
        TypeError,
        RecursionError,
    ) as exc:
        return None, str(exc)


def adaptive_scalar_update(
    z, x, p, initialized, innovation_score, q_factor
):
    """Predict and correct one scalar state using adaptive Q."""

    if not initialized:
        return (
            float(z), 1.0, True,
            float(innovation_score), float(q_factor), float(z)
        )

    # Prediction
    x_pred = float(x)
    q = float(np.clip(
        BASE_PROCESS_Q * q_factor,
        ADAPTIVE_Q_MIN,
        ADAPTIVE_Q_MAX
    ))
    p_pred = float(p + q)

    # Innovation: measurement minus predicted estimate
    innovation = float(z - x_pred)

    # Innovation covariance
    innovation_cov = max(p_pred + MEASUREMENT_R, 1e-12)

    normalized_innovation = (
        abs(innovation) / np.sqrt(innovation_cov)
    )

    # Smooth innovation score
    score = (
        (1.0 - INNOVATION_SMOOTHING) * innovation_score
        + INNOVATION_SMOOTHING * normalized_innovation
    )

    # Adapt process-noise multiplier
    factor = float(np.clip(
        score / INNOVATION_THRESHOLD, 0.5, 4.0
    ))

    # Kalman gain
    gain = p_pred / innovation_cov

    # Correction
    x_new = x_pred + gain * innovation
    p_new = max((1.0 - gain) * p_pred, 1e-12)

    return (
        float(x_new),
        float(p_new),
        True,
        float(score),
        factor,
        x_pred
    )


def update_filter_bank(measurements, xs, ps,
                       initialized, scores, factors):
    """Update four independent scalar filters."""

    filtered = np.zeros(4)
    predictions = np.zeros(4)

    for i in range(4):
        (
            xs[i], ps[i], initialized[i],
            scores[i], factors[i], predictions[i]
        ) = adaptive_scalar_update(
            float(measurements[i]),
            xs[i],
            ps[i],
            bool(initialized[i]),
            scores[i],
            factors[i]
        )

        filtered[i] = xs[i]

    return filtered, predictions


def receive_data():
    global previous_raw_angles, previous_timestamp

    print(
        f"Listening for ESP32 packets on UDP {ESP32_PORT}",
        flush=True
    )

    while running:
        try:
            data, sender = esp32_sock.recvfrom(4096)

        except socket.timeout:
            continue

        except OSError:
            break

        # Stage 1: validate before changing filter state
        packet, error = validate_packet(data, previous_timestamp)

        if error is not None:
            print(
                f"Packet rejected from {sender}: {error}",
                flush=True
            )
            continue

        timestamp = float(packet["timestamp"])
        joints = np.array(
            [float(packet[f"j{i}"]) for i in range(1, 5)],
            dtype=float
        )
        gripper = packet["gripper"]

        # Stage 2: calculate raw angular velocities
        if previous_timestamp is None:
            dt = DEFAULT_DT
            raw_velocity = np.zeros(4)
        else:
            dt = float(np.clip(
                timestamp - previous_timestamp,
                MIN_DT,
                MAX_DT
            ))
            raw_velocity = (
                joints - previous_raw_angles
            ) / dt

        # Stage 3: adaptive Kalman filtering
        filtered_angle, angle_prediction = update_filter_bank(
            joints,
            angle_x,
            angle_P,
            angle_initialized,
            angle_innovation_score,
            angle_q_factor
        )

        filtered_velocity, velocity_prediction = update_filter_bank(
            raw_velocity,
            velocity_x,
            velocity_P,
            velocity_initialized,
            velocity_innovation_score,
            velocity_q_factor
        )

        # Stage 4: prepare Unity packet
        unity_packet = {
            "timestamp": timestamp,
            "j1": float(filtered_angle[0]),
            "j2": float(filtered_angle[1]),
            "j3": float(filtered_angle[2]),
            "j4": float(filtered_angle[3]),
            "v1": float(filtered_velocity[0]),
            "v2": float(filtered_velocity[1]),
            "v3": float(filtered_velocity[2]),
            "v4": float(filtered_velocity[3]),
            "gripper": gripper,
        }

        # Stage 5: forward filtered values to Unity
        try:
            unity_sock.sendto(
                json.dumps(unity_packet).encode("utf-8"),
                (UNITY_HOST, UNITY_PORT)
            )

        except OSError as exc:
            print(f"Unity UDP send failed: {exc}", flush=True)

        # Update ordering state only after packet validation
        # and filter processing have succeeded.
        previous_raw_angles = joints.copy()
        previous_timestamp = timestamp

        print(
            f"Accepted packet | "
            f"Angles={np.round(filtered_angle, 2).tolist()} | "
            f"Velocities={np.round(filtered_velocity, 2).tolist()}",
            flush=True
        )


if __name__ == "__main__":
    try:
        print("TwinSync-CPS adaptive estimator started")
        print(f"ESP32 input: UDP {ESP32_PORT}")
        print(f"Unity output: {UNITY_HOST}:{UNITY_PORT}")

        receive_data()

    except KeyboardInterrupt:
        print("\nStopping estimator...")

    finally:
        running = False
        esp32_sock.close()
        unity_sock.close()
