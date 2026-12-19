import os
import sys
import pandas as pd

def verify_all():
    print("=== QCST BENCHMARK LEDGER VERIFICATION ===\n")
    errors = []

    # 1. Verify Benchmark #1 (5-Seed Shifting 3D Maze at Episode 3,020)
    runs = [3, 4, 5, 6, 7]
    b1_dir = os.path.join("benchmarks", "unity-shifting-maze")
    std_total, qcst_total = 0, 0

    for r in runs:
        s_path = os.path.join(b1_dir, f"Run{r}_Standard.csv")
        q_path = os.path.join(b1_dir, f"Run{r}_QCST.csv")
        if not os.path.exists(s_path) or not os.path.exists(q_path):
            errors.append(f"Missing Benchmark #1 CSV for Run {r}")
            continue

        df_s = pd.read_csv(s_path)
        df_q = pd.read_csv(q_path)

        # Evaluate at Episode 3020
        s_row = df_s[df_s["Episode"] == 3020].iloc[0]
        q_row = df_q[df_q["Episode"] == 3020].iloc[0]

        s_wins, q_wins = int(s_row["TotalWins"]), int(q_row["TotalWins"])
        std_total += s_wins
        qcst_total += q_wins
        print(f"Benchmark #1 Run {r} (Ep 3,020): Standard = {s_wins:,} wins | QCST = {q_wins:,} wins")

    print(f"--> 5-Seed Combined Total: Standard = {std_total:,} wins | QCST = {qcst_total:,} wins (Net: +{qcst_total - std_total:,})\n")
    if std_total != 5732 or qcst_total != 6242:
        errors.append(f"Benchmark #1 totals mismatch: expected (5732, 6242), got ({std_total}, {qcst_total})")

    # 2. Verify Benchmark #2 (3D Raycast Vision + Walls)
    b2_dir = os.path.join("benchmarks", "unity-raycast-obstacles")
    r_s_path = os.path.join(b2_dir, "Bench2_Raycast_Standard.csv")
    r_q_path = os.path.join(b2_dir, "Bench2_Raycast_QCST.csv")
    if os.path.exists(r_s_path) and os.path.exists(r_q_path):
        df_rs = pd.read_csv(r_s_path)
        df_rq = pd.read_csv(r_q_path)
        rs_3360 = int(df_rs[df_rs["Episode"] == 3360]["TotalWins"].iloc[0])
        rq_3360 = int(df_rq[df_rq["Episode"] == 3360]["TotalWins"].iloc[0])
        rs_peak = float(df_rs["Last20WinRate"].max())
        rq_peak = float(df_rq["Last20WinRate"].max())
        print(f"Benchmark #2 Raycast (Ep 3,360): Standard = {rs_3360} wins (Peak {rs_peak}%) | QCST = {rq_3360} wins (Peak {rq_peak}%)\n")
    else:
        errors.append("Missing Benchmark #2 Raycast CSV files")

    # 3. Verify Benchmark #3 (Dummy 10Hz Clock Ablation at Episode 3,020)
    b3_dir = os.path.join("benchmarks", "ablation-dummy-clock")
    a_d_path = os.path.join(b3_dir, "Ablation_DummyClock.csv")
    a_q_path = os.path.join(b3_dir, "Ablation_FullQCST.csv")
    if os.path.exists(a_d_path) and os.path.exists(a_q_path):
        df_ad = pd.read_csv(a_d_path)
        df_aq = pd.read_csv(a_q_path)
        ad_3020 = int(df_ad[df_ad["Episode"] == 3020]["TotalWins"].iloc[0])
        aq_3020 = int(df_aq[df_aq["Episode"] == 3020]["TotalWins"].iloc[0])
        print(f"Benchmark #3 Ablation (Ep 3,020): DummyClock = {ad_3020:,} wins | FullQCST = {aq_3020:,} wins\n")
    else:
        errors.append("Missing Benchmark #3 Ablation CSV files")

    # 4. Verify Core Files & Trained Checkpoints Exist
    required_files = [
        "core/cognitive_loop.py",
        "engines/adaptation/QCSTModule.cs",
        "engines/reasoning/sae_interpretability.py",
        "models/bench1_qcst_best.pt",
        "models/bench1_standard_best.pt",
        "models/bench2_raycast_qcst.pt",
        "models/bench3_ablation_dummyclock.pt",
    ]
    for rf in required_files:
        if not os.path.exists(rf):
            errors.append(f"Missing required artifact: {rf}")

    if errors:
        print("VERIFICATION FAILED:")
        for e in errors:
            print("  -", e)
        sys.exit(1)

    print("SUCCESS: All 14 benchmark CSVs, metrics, scripts, and model checkpoints verified!")

if __name__ == "__main__":
    verify_all()
