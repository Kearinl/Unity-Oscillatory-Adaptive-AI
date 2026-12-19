# QCST Core - Cognitive State & Event Coordination Loop
import math

class QCSTCore:
    def __init__(self, use_qcst=True, superposition_strength=0.5, base_freq=7.83, alert_freq=40.0, reduction_threshold=0.85):
        self.use_qcst = use_qcst
        self.superposition_strength = superposition_strength
        self.base_freq = base_freq
        self.alert_freq = alert_freq
        self.reduction_threshold = reduction_threshold
        self.neural_state = 0.0
        self.current_freq = base_freq
        self.phase_timer = 0.0
        self.reduction_events = 0

    def reset(self):
        self.neural_state = 0.0
        self.current_freq = self.base_freq

    def step(self, dt: float, action_intensity: float, high_alert: bool) -> bool:
        if not self.use_qcst:
            return False
        self.current_freq = self.alert_freq if high_alert else self.base_freq
        self.phase_timer += dt
        wave = abs(math.sin(self.phase_timer * self.current_freq))
        self.neural_state += action_intensity * self.superposition_strength * wave * dt
        if self.neural_state >= self.reduction_threshold:
            self.neural_state = 0.0
            self.reduction_events += 1
            return True
        return False
