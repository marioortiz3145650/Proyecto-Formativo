import os
import sys
import json
import argparse
import time
import torch
import torch.nn as nn
import torch.optim as optim
from torch.utils.data import DataLoader
from torchvision import transforms, datasets

# Agregar directorio raíz al path para importar ml.model
BASE_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.append(BASE_DIR)

from ml.model import DigitCNN, CLASSES, NUM_CLASSES

def get_args():
    parser = argparse.ArgumentParser(description="Entrenamiento de Modelo PyTorch para Dígitos de Báscula")
    parser.add_argument("--dataset_dir", type=str, default=os.path.join(BASE_DIR, "dataset"), help="Ruta del dataset")
    parser.add_argument("--output_dir", type=str, default=os.path.join(BASE_DIR, "models"), help="Ruta para guardar modelo")
    parser.add_argument("--epochs", type=int, default=25, help="Número de épocas")
    parser.add_argument("--batch_size", type=int, default=32, help="Tamaño de batch")
    parser.add_argument("--lr", type=float, default=0.001, help="Learning rate")
    return parser.parse_args()

def train():
    args = get_args()
    os.makedirs(args.output_dir, exist_ok=True)
    device = torch.device("cuda" if torch.cuda.is_available() else "cpu")
    print(f"[TRAIN] Iniciando entrenamiento en dispositivo: {device}")

    # Data Augmentation moderado sin deformar dígitos
    train_transform = transforms.Compose([
        transforms.Grayscale(num_output_channels=1),
        transforms.Resize((28, 28)),
        transforms.RandomRotation(degrees=7),
        transforms.RandomAffine(degrees=0, translate=(0.04, 0.04), scale=(0.95, 1.05)),
        transforms.ToTensor(),
        transforms.Normalize((0.5,), (0.5,))
    ])

    val_transform = transforms.Compose([
        transforms.Grayscale(num_output_channels=1),
        transforms.Resize((28, 28)),
        transforms.ToTensor(),
        transforms.Normalize((0.5,), (0.5,))
    ])

    train_path = os.path.join(args.dataset_dir, "train")
    val_path = os.path.join(args.dataset_dir, "val")

    if not os.path.exists(train_path) or not any(os.scandir(train_path)):
        print(f"[WARN] El directorio del dataset {train_path} no contiene imagenes de entrenamiento.")
        print("Por favor, organice imagenes en las carpetas: dataset/train/0 .. 9 y dataset/train/decimal")
        return

    try:
        train_dataset = datasets.ImageFolder(root=train_path, transform=train_transform)
        val_dataset = datasets.ImageFolder(root=val_path, transform=val_transform) if os.path.exists(val_path) else train_dataset

        train_loader = DataLoader(train_dataset, batch_size=args.batch_size, shuffle=True)
        val_loader = DataLoader(val_dataset, batch_size=args.batch_size, shuffle=False)

        print(f"[DATA] Dataset cargado: {len(train_dataset)} imagenes de entrenamiento.")
    except Exception as e:
        print(f"[ERROR] Error al cargar dataset: {e}")
        return

    model = DigitCNN(num_classes=NUM_CLASSES).to(device)
    criterion = nn.CrossEntropyLoss()
    optimizer = optim.Adam(model.parameters(), lr=args.lr)

    best_acc = 0.0
    best_model_path = os.path.join(args.output_dir, "digit_model.pt")

    for epoch in range(args.epochs):
        model.train()
        running_loss = 0.0
        correct = 0
        total = 0

        for images, labels in train_loader:
            images, labels = images.to(device), labels.to(device)
            optimizer.zero_grad()
            outputs = model(images)
            loss = criterion(outputs, labels)
            loss.backward()
            optimizer.step()

            running_loss += loss.item() * images.size(0)
            _, predicted = torch.max(outputs, 1)
            total += labels.size(0)
            correct += (predicted == labels).sum().item()

        epoch_loss = running_loss / total
        epoch_acc = (correct / total) * 100.0

        # Evaluación en Validación
        model.eval()
        val_correct = 0
        val_total = 0
        with torch.no_grad():
            for images, labels in val_loader:
                images, labels = images.to(device), labels.to(device)
                outputs = model(images)
                _, predicted = torch.max(outputs, 1)
                val_total += labels.size(0)
                val_correct += (predicted == labels).sum().item()

        val_acc = (val_correct / val_total) * 100.0 if val_total > 0 else epoch_acc

        print(f"Época [{epoch+1:02d}/{args.epochs:02d}] - Loss: {epoch_loss:.4f} | Acc Train: {epoch_acc:.2f}% | Acc Val: {val_acc:.2f}%")

        if val_acc >= best_acc:
            best_acc = val_acc
            torch.save(model.state_dict(), best_model_path)

    # Guardar mapa de clases
    classes_path = os.path.join(args.output_dir, "classes.json")
    with open(classes_path, 'w', encoding='utf-8') as f:
        json.dump(CLASSES, f, indent=2)

    print(f"✅ Entrenamiento completado. Mejor modelo guardado en: {best_model_path} (Precisión: {best_acc:.2f}%)")

if __name__ == "__main__":
    train()
