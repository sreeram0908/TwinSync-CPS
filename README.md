# TwinSync-CPS 🤖
### Digital-Twin Framework for Real-Time State Synchronization and Predictive Collision Prevention in Human–Robot Collaborative Workspaces

## 📌 Overview

TwinSync-CPS is a Digital Twin framework designed to enhance safety in human–robot collaborative workspaces, particularly those involving high-payload robotic arms.

The system synchronizes a physical robotic arm with its virtual representation in Unity using real-time sensor data. It integrates LiDAR-based human proximity monitoring and Kalman filtering to estimate system states and support predictive collision-risk assessment.

By combining robotics, sensor fusion, state estimation and digital-twin technology, TwinSync-CPS aims to provide an additional layer of safety in collaborative robotic environments.

## 🏗️ System Architecture

The framework consists of the following components:

- **ESP32:** Acquires real-time robotic joint-angle measurements.
- **2D LiDAR:** Monitors human proximity within the robotic workspace.
- **Raspberry Pi:** Processes sensor data, performs Kalman filtering and evaluates collision risks.
- **UDP Communication:** Enables low-overhead data transmission between system components.
- **Unity:** Provides a virtual representation of the physical robotic arm and visualizes its movements.

## ✨ Key Features

- Real-time synchronization between the physical robot and its digital twin.
- Adaptive Kalman filtering for improved state estimation.
- Joint-angle and angular-velocity estimation.
- LiDAR-based human proximity monitoring.
- Predictive collision-risk assessment.
- 3D robotic visualization using Unity.
- Preventive stopping mechanisms based on safety conditions.

## 🛠️ Technologies Used

| Component | Technology |
|---|---|
| Robotic Controller | ESP32 |
| Processing Unit | Raspberry Pi |
| Human Detection | 2D LiDAR |
| State Estimation | Adaptive Kalman Filter |
| Communication | UDP |
| Digital Twin | Unity |
| Programming Languages | Python, C# |

## 📂 Repository Structure

```text
TwinSync-CPS/
│
├── twinsync auto/
│   └── ESP32 and Raspberry Pi simulation
│
├── TwinSyncCPS/
│   └── Unity Digital Twin project
│
├── README.md
└── .gitignore
```

## 🔬 Methodology

1. **Data Acquisition:** Collect robotic joint-angle measurements and LiDAR distance readings.
2. **State Estimation:** Apply Kalman filtering to reduce measurement noise and estimate robot states.
3. **Human Proximity Monitoring:** Process LiDAR measurements to determine human proximity to the robot.
4. **Collision-Risk Assessment:** Evaluate the estimated robot and human states to identify potential collision risks.
5. **Digital Twin Synchronization:** Update the Unity environment using real-time processed sensor data.
6. **Preventive Response:** Trigger appropriate stopping actions when safety conditions are violated.

## 🎯 Objectives

- Develop a real-time digital-twin representation of a physical robotic arm.
- Improve robot-state estimation using adaptive filtering techniques.
- Monitor human proximity in collaborative workspaces.
- Predict potential collision risks using estimated system states.
- Explore predictive safety mechanisms for human–robot collaboration.

## 📊 Project Status

**Under Development**

The project focuses on developing and validating a predictive safety framework for collaborative robotic environments.

## 📚 Safety Reference

The project considers the principles of **ISO/TS 15066** for collaborative robot safety, particularly Speed and Separation Monitoring (SSM).

*TwinSync-CPS is a research prototype and is not a certified industrial safety system.*

## 👨‍💻 Contributors

- **Sreeram GM**
- **Naveenraj J**

## 📄 License

To be updated.
