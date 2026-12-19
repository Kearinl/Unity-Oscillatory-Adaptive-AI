# QCST - Universal Cognitive Architecture
[![Verify Benchmarks & Interpretability](https://github.com)](https://github.com)
An experimental, modular cognitive framework designed to model **perception, memory, reasoning, learning, and adaptive behavior** across artificial environments—strictly separating conventional machine learning from experimental quantum-inspired control mechanics.

---

## Empirical Benchmark #1: Shifting 3D Maze (5 Independent Seeds)

![QCST 5-Seed Benchmark](benchmarks/unity-shifting-maze/benchmark1_5seed_chart.png)

To test whether threat-reactive oscillatory dynamics (`7.83 Hz` baseline shifting to `40.0 Hz` near hazards) and discrete threshold resets (`objectiveReductionThreshold`) prevent habit lock-in without extra neural network layers, we ran a controlled A/B benchmark across **5 random seeds** (`15,100+` combined episodes) in Unity 6 + ML-Agents:

| Seed / Run | Standard RL Wins | QCST Wins | Standard Win % | QCST Win % | Winner |
| :--- | :---: | :---: | :---: | :---: | :--- |

| **Run 3** *(Default Seed)* | 513 | **1,363** | 17.0% | **45.1%** | **QCST (+850 wins)** |
| **Run 4** *(`--seed=42`)* | 1,111 | **1,491** | 36.8% | **49.4%** | **QCST (+380 wins)** |
| **Run 5** *(`--seed=99`)* | **1,236** | 722 | **40.9%** | 23.9% | **Standard (+514 wins)** |
| **Run 6** *(`--seed=123`)* | 1,477 | **1,673** | 48.9% | **55.4%** | **QCST (+196 wins)** |
| **Run 7** *(`--seed=777`)* | **1,395** | 993 | **46.2%** | 32.9% | **Standard (+402 wins)** |
| **5-Seed Combined Total** | **5,732 wins** | **6,242 wins** | **38.0% avg** | **41.3% avg** | **QCST (+510 net wins)** |


---

## Empirical Benchmark #2: 3D Raycast Vision + Solid Walls + Moving Hazard

![QCST Raycast Benchmark](benchmarks/unity-raycast-obstacles/benchmark2_raycast_chart.png)

- **Setup:** Removed exact target coordinates; forced agents to steer using 15-ray 3D line-of-sight sensors (`RayPerceptionSensor3D`) around solid walls and a patrolling enemy (`--seed=42`).
- **Result:** **QCST Raycast AI outperformed Standard Raycast AI (`696` vs. `489` wins at Ep 3,360, +42.3% more wins)**, and both agents reached **`90.0%` peak rolling mastery** (with QCST surging to `742` wins by Ep 3,860). High-frequency (`40 Hz`) waves alias at `DecisionPeriod = 5` under complex raycast inputs—motivating tunable `alertFrequency` controls in `QCSTModule.cs`.

---

## Empirical Benchmark #3: Dummy Clock Ablation Study

![QCST Ablation Study](benchmarks/ablation-dummy-clock/benchmark3_ablation_chart.png)

- **Setup:** Tested **Full QCST** (`7.83-40 Hz` threat shift + threshold resets) against a **Dummy 10Hz Clock** (constant sine/cosine timer with zero threat shifts or resets) on `--seed=42`.
- **Result:** Both oscillatory agents beat the Standard Zeros baseline (`1,111` wins) and held `95%-100%` post-flip stability (`DummyClock`: `1,188` wins vs. `FullQCST`: `1,143` wins at Ep 3,020). This isolates the mechanism: **giving memoryless RL agents an internal phase clock drives post-flip stability**, while discrete threshold resets provide interpretable decision checkpoints.

---

## Plug-and-Play Unity Integration (`QCSTModule.cs`)

Attach `engines/adaptation/QCSTModule.cs` to any Unity ML-Agents `Agent` GameObject and add 3 lines:
1. `qcst.ResetState();` inside `OnEpisodeBegin()`
2. `qcst.AppendObservations(sensor);` inside `CollectObservations()` *(add `+2` to Vector Observation Space Size)*
3. `bool didReset = qcst.TickQCST(actionIntensity, threatNearby);` inside `OnActionReceived()`

## Glass-Box Interpretability (`sae_interpretability.py`)

Run `python engines/reasoning/sae_interpretability.py` to train a Sparse Autoencoder (SAE) over the 8D observation/oscillator vectors and inspect which latent features fire during `40.0 Hz` hazard alerts vs. `7.83 Hz` normal navigation.

## Trained PyTorch Checkpoints (`models/`)

Pre-trained PyTorch policy weights (`448 KB – 667 KB` each) from our top benchmark runs are included in `models/`:
- `models/bench1_qcst_best.pt` — Top QCST policy from Benchmark #1 (`Run 6`, 1,673 wins).
- `models/bench1_standard_best.pt` — Top Standard RL baseline policy from Benchmark #1 (`Run 5`).
- `models/bench2_raycast_qcst.pt` — Trained 15-ray 3D Raycast + moving obstacle QCST policy (`90%` peak rolling mastery).
- `models/bench3_ablation_dummyclock.pt` — Trained 10Hz Dummy Clock ablation policy (`2,119` total wins).

## Conceptual Origins
This empirical benchmark suite and `QCSTModule.cs` component originated from the broader theoretical cognitive framework explored in **[QCST (Quantum Cognitive Synthesis Theory)](https://github.com/Kearinl/QCST/)**, isolated here into a testable, classical reinforcement learning control architecture.

## License
MIT License
