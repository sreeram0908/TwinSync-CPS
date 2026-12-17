import json
import socket
import time
import os

# Raspberry Pi container address
PI_HOST = os.getenv("PI_HOST", "raspberry-pi")
PI_PORT = int(os.getenv("PI_PORT", "5000"))

FRAME_RATE = 50
FRAME_DELAY = 1 / FRAME_RATE

# UDP socket
sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)

# Load prerecorded robot sensor data
with open("trajectory.json", "r") as file:
    data = json.load(file)

frames = data["frames"]

print("TwinSync ESP32 Simulator started")
print(f"Loaded {len(frames)} frames")
print(f"Sending to {PI_HOST}:{PI_PORT}")
print("Streaming continuously...")


# =========================================================
# CONTINUOUS LOOP
# =========================================================

cycle = 0

while True:

    cycle += 1

    print("")
    print("=================================")
    print(f"STARTING TRAJECTORY CYCLE {cycle}")
    print("=================================")

    # Send every frame
    for frame in frames:

        # Create packet
        packet = {
            "timestamp": time.time(),

            "j1": frame["j1"],
            "j2": frame["j2"],
            "j3": frame["j3"],
            "j4": frame["j4"],

            "gripper": frame["gripper"]
        }

        # Convert JSON → bytes
        message = json.dumps(packet).encode("utf-8")

        # Send UDP packet to Raspberry Pi
        sock.sendto(message, (PI_HOST, PI_PORT))

        # Maintain 50 Hz streaming
        time.sleep(FRAME_DELAY)

    print(f"Trajectory cycle {cycle} completed.")

    # Small pause before starting next cycle
    time.sleep(1)