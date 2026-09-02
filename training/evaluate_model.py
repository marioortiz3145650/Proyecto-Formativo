import os
import sys
import argparse
import torch
from torch.utils.data import DataLoader
from torchvision import transforms, datasets

BASE_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.append(BASE_DIR)

from ml.model import DigitCNN, CLASSES, NUM_CLASSES

def evaluate():
    parser = argparse.ArgumentParser(description="Evaluación de Modelo PyTorch sobre conjunto Test")
    parser.add_argument("--test_dir", type=str, default=os.path.join(BASE_DIR, "dataset", "test"))
    parser.add_argument("--model_path", type=str, default=os.path.join(BASE_DIR, "models", "digit_model.pt"))
    args = parser.parse_args()

    if not os.path.exists(args.model_path):
        print(f"[ML] Modelo PyTorch no encontrado en {args.model_path}")
        return

    if not os.path.exists(args.test_dir) or not any(os.scandir(args.test_dir)):
        print(f"[TEST] El directorio de pruebas {args.test_dir} esta vacio.")
        return

    device = torch.device("cuda" if torch.cuda.is_available() else "cpu")
    model = DigitCNN(num_classes=NUM_CLASSES).to(device)
    model.load_state_dict(torch.load(args.model_path, map_location=device))
    model.eval()

    test_transform = transforms.Compose([
        transforms.Grayscale(num_output_channels=1),
        transforms.Resize((28, 28)),
        transforms.ToTensor(),
        transforms.Normalize((0.5,), (0.5,))
    ])

    test_dataset = datasets.ImageFolder(root=args.test_dir, transform=test_transform)
    test_loader = DataLoader(test_dataset, batch_size=16, shuffle=False)

    correct = 0
    total = 0
    with torch.no_grad():
        for images, labels in test_loader:
            images, labels = images.to(device), labels.to(device)
            outputs = model(images)
            _, predicted = torch.max(outputs, 1)
            total += labels.size(0)
            correct += (predicted == labels).sum().item()

    acc = (correct / total) * 100.0 if total > 0 else 0.0
    print(f"📊 Evaluación sobre {total} imágenes de prueba:")
    print(f"🎯 Precisión (Accuracy): {acc:.2f}% ({correct}/{total})")

if __name__ == "__main__":
    evaluate()
