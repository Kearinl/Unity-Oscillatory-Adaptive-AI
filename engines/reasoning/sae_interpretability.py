import torch
import torch.nn as nn

class QCSTSparseAutoencoder(nn.Module):
    def __init__(self, input_dim=8, hidden_dim=32):
        super().__init__()
        self.encoder = nn.Sequential(nn.Linear(input_dim, hidden_dim), nn.ReLU())
        self.decoder = nn.Linear(hidden_dim, input_dim)

    def forward(self, x):
        features = self.encoder(x)
        reconstructed = self.decoder(features)
        return reconstructed, features

if __name__ == '__main__':
    torch.manual_seed(42)
    normal_states = torch.tensor([
        [0.0, 0.1, -0.5, -0.5, 0.0, 1.2, 0.20,  0.45],
        [-0.2, 0.1, 0.1, -0.3, 0.0, 0.6, 0.45, -0.30],
    ], dtype=torch.float32)

    alert_states = torch.tensor([
        [-0.3, 0.1, -0.1, -0.2, 0.0, 0.8, 0.82,  0.98],
        [0.4,  0.1, -0.1,  0.1, 0.0, 0.8, 0.84, -0.95],
    ], dtype=torch.float32)

    train_data = torch.cat([normal_states.repeat(200, 1), alert_states.repeat(200, 1)], dim=0)
    train_data += torch.randn_like(train_data) * 0.03

    sae = QCSTSparseAutoencoder(input_dim=8, hidden_dim=32)
    optimizer = torch.optim.Adam(sae.parameters(), lr=0.01)

    for _ in range(400):
        recon, feats = sae(train_data)
        loss = nn.MSELoss()(recon, train_data) + 0.05 * feats.abs().mean()
        optimizer.zero_grad()
        loss.backward()
        optimizer.step()

    with torch.no_grad():
        _, norm_feats = sae(normal_states)
        _, alert_feats = sae(alert_states)

    diff = alert_feats.mean(dim=0) - norm_feats.mean(dim=0)
    print('=== QCST GLASS-BOX SAE INTERPRETABILITY REPORT ===')
    print('Top SAE Features firing on 40Hz Alert / Pre-Reset States:', torch.topk(diff, 3).indices.tolist())
    print('Top SAE Features firing on 7.83Hz Normal Navigation:     ', torch.topk(-diff, 3).indices.tolist())
    print(f'Feature Sparsity (% inactive neurons): {(alert_feats == 0).float().mean().item()*100:.1f}%')
