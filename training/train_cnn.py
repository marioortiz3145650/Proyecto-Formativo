import os
import torch
import torch.nn as nn
import torch.optim as optim
from torchvision import datasets, transforms
from torch.utils.data import DataLoader, Subset
import numpy as np
import matplotlib.pyplot as plt
from sklearn.metrics import classification_report, confusion_matrix
import seaborn as sns
import random
import time
import json

# ==========================================
# 1. CONFIGURACIÓN Y REPRODUCIBILIDAD
# ==========================================
def set_seed(seed=42):
    random.seed(seed)
    np.random.seed(seed)
    torch.manual_seed(seed)
    if torch.cuda.is_available():
        torch.cuda.manual_seed_all(seed)
    
set_seed(42)

DATA_DIR = 'dataset'
MODEL_DIR = 'models'
os.makedirs(MODEL_DIR, exist_ok=True)
MODEL_PATH = os.path.join(MODEL_DIR, 'digit_model.pth')
META_PATH = os.path.join(MODEL_DIR, 'digit_model_meta.json')

BATCH_SIZE = 64
EPOCHS = 50
PATIENCE = 7
DEVICE = torch.device("cuda" if torch.cuda.is_available() else "cpu")

print("="*50)
print(f"DISPOSITIVO DETECTADO: {DEVICE}")
print("="*50)

# ==========================================
# 2. DEFINICIÓN DEL MODELO (CNN)
# ==========================================
class DigitCNN(nn.Module):
    def __init__(self):
        super(DigitCNN, self).__init__()
        # Arquitectura diseñada para extraer características de dígitos 32x32
        self.features = nn.Sequential(
            nn.Conv2d(3, 32, kernel_size=3, padding=1),
            nn.BatchNorm2d(32),
            nn.ReLU(),
            nn.MaxPool2d(2), # -> 16x16
            
            nn.Conv2d(32, 64, kernel_size=3, padding=1),
            nn.BatchNorm2d(64),
            nn.ReLU(),
            nn.MaxPool2d(2), # -> 8x8
            
            nn.Conv2d(64, 128, kernel_size=3, padding=1),
            nn.BatchNorm2d(128),
            nn.ReLU(),
            nn.MaxPool2d(2), # -> 4x4
        )
        self.classifier = nn.Sequential(
            nn.Dropout(0.5), # Regularización
            nn.Linear(128 * 4 * 4, 256),
            nn.ReLU(),
            nn.Dropout(0.5),
            nn.Linear(256, 10)
        )
        
    def forward(self, x):
        x = self.features(x)
        x = x.view(x.size(0), -1) # Flatten
        x = self.classifier(x)
        return x

# ==========================================
# 3. CARGA DE DATOS (DATA LOADERS)
# ==========================================
# Normalización estándar para [-1, 1]
norm_mean = [0.5, 0.5, 0.5]
norm_std = [0.5, 0.5, 0.5]

# Augmentations SOLO para Train
train_transform = transforms.Compose([
    transforms.RandomRotation(5),
    transforms.ColorJitter(brightness=0.1, contrast=0.1),
    transforms.ToTensor(),
    transforms.Normalize(norm_mean, norm_std)
])

# Validation y Test NUNCA llevan augmentations, solo conversión y normalización
eval_transform = transforms.Compose([
    transforms.ToTensor(),
    transforms.Normalize(norm_mean, norm_std)
])

train_dataset = datasets.ImageFolder(os.path.join(DATA_DIR, 'train'), transform=train_transform)
val_dataset = datasets.ImageFolder(os.path.join(DATA_DIR, 'val'), transform=eval_transform)
test_dataset = datasets.ImageFolder(os.path.join(DATA_DIR, 'test'), transform=eval_transform)

train_loader = DataLoader(train_dataset, batch_size=BATCH_SIZE, shuffle=True)
val_loader = DataLoader(val_dataset, batch_size=BATCH_SIZE, shuffle=False)
test_loader = DataLoader(test_dataset, batch_size=BATCH_SIZE, shuffle=False)

# Separar índices de Test en Reales y Sintéticos para evaluación detallada
test_real_indices = []
test_synth_indices = []
for idx, (path, _) in enumerate(test_dataset.samples):
    filename = os.path.basename(path)
    if filename.startswith('real_'):
        test_real_indices.append(idx)
    else:
        test_synth_indices.append(idx)
        
test_real_loader = DataLoader(Subset(test_dataset, test_real_indices), batch_size=BATCH_SIZE, shuffle=False)
test_synth_loader = DataLoader(Subset(test_dataset, test_synth_indices), batch_size=BATCH_SIZE, shuffle=False)

# Guardar metadatos para la inferencia futura
with open(META_PATH, 'w') as f:
    json.dump({
        'mean': norm_mean,
        'std': norm_std,
        'classes': train_dataset.classes,
        'input_size': [32, 32]
    }, f)

# ==========================================
# 4. BUCLE DE ENTRENAMIENTO
# ==========================================
def train_model():
    model = DigitCNN().to(DEVICE)
    criterion = nn.CrossEntropyLoss()
    optimizer = optim.AdamW(model.parameters(), lr=0.001, weight_decay=1e-4)
    
    best_val_loss = float('inf')
    epochs_no_improve = 0
    history = {'train_loss': [], 'train_acc': [], 'val_loss': [], 'val_acc': []}
    
    print("\nIniciando Entrenamiento...")
    start_time = time.time()
    
    for epoch in range(EPOCHS):
        model.train()
        running_loss = 0.0
        correct = 0
        total = 0
        
        for inputs, labels in train_loader:
            inputs, labels = inputs.to(DEVICE), labels.to(DEVICE)
            
            optimizer.zero_grad()
            outputs = model(inputs)
            loss = criterion(outputs, labels)
            loss.backward()
            optimizer.step()
            
            running_loss += loss.item() * inputs.size(0)
            _, predicted = torch.max(outputs, 1)
            total += labels.size(0)
            correct += (predicted == labels).sum().item()
            
        epoch_train_loss = running_loss / total
        epoch_train_acc = correct / total
        
        # Validation
        model.eval()
        val_loss = 0.0
        val_correct = 0
        val_total = 0
        
        with torch.no_grad():
            for inputs, labels in val_loader:
                inputs, labels = inputs.to(DEVICE), labels.to(DEVICE)
                outputs = model(inputs)
                loss = criterion(outputs, labels)
                
                val_loss += loss.item() * inputs.size(0)
                _, predicted = torch.max(outputs, 1)
                val_total += labels.size(0)
                val_correct += (predicted == labels).sum().item()
                
        epoch_val_loss = val_loss / val_total
        epoch_val_acc = val_correct / val_total
        
        history['train_loss'].append(epoch_train_loss)
        history['train_acc'].append(epoch_train_acc)
        history['val_loss'].append(epoch_val_loss)
        history['val_acc'].append(epoch_val_acc)
        
        print(f"Epoch {epoch+1:02d}/{EPOCHS} | Train Loss: {epoch_train_loss:.4f} Acc: {epoch_train_acc:.4f} | Val Loss: {epoch_val_loss:.4f} Acc: {epoch_val_acc:.4f}", end="")
              
        # Early Stopping & Model Checkpoint
        if epoch_val_loss < best_val_loss:
            best_val_loss = epoch_val_loss
            torch.save(model.state_dict(), MODEL_PATH)
            epochs_no_improve = 0
            print(" -> Mejor modelo guardado! [OK]")
        else:
            epochs_no_improve += 1
            print(f" -> Sin mejora ({epochs_no_improve}/{PATIENCE})")
            if epochs_no_improve >= PATIENCE:
                print(f"\n[!] Early Stopping activado. No hubo mejoras en {PATIENCE} epochs.")
                break
                
    t = time.time() - start_time
    print(f"\nEntrenamiento completado en {t // 60:.0f}m {t % 60:.0f}s")
    return history

# ==========================================
# 5. EVALUACIÓN Y MÉTRICAS
# ==========================================
def evaluate_loader(model, loader, name):
    if not loader.dataset: return [], []
    
    model.eval()
    all_preds = []
    all_labels = []
    
    with torch.no_grad():
        for inputs, labels in loader:
            inputs, labels = inputs.to(DEVICE), labels.to(DEVICE)
            outputs = model(inputs)
            _, preds = torch.max(outputs, 1)
            all_preds.extend(preds.cpu().numpy())
            all_labels.extend(labels.cpu().numpy())
            
    print(f"\n{'='*50}")
    print(f"EVALUACIÓN: {name}")
    print(f"{'='*50}")
    print(classification_report(all_labels, all_preds, target_names=train_dataset.classes, digits=4))
    return all_labels, all_preds

def main():
    history = train_model()
    
    # 1. Gráficas de Entrenamiento
    plt.figure(figsize=(12, 5))
    plt.subplot(1, 2, 1)
    plt.plot(history['train_loss'], label='Train')
    plt.plot(history['val_loss'], label='Validation')
    plt.title('Pérdida (Loss)')
    plt.legend()
    plt.grid(True)
    
    plt.subplot(1, 2, 2)
    plt.plot(history['train_acc'], label='Train')
    plt.plot(history['val_acc'], label='Validation')
    plt.title('Precisión (Accuracy)')
    plt.legend()
    plt.grid(True)
    plt.savefig('models/training_curves.png')
    plt.close()
    
    # 2. Cargar el MEJOR modelo guardado por Early Stopping
    model = DigitCNN().to(DEVICE)
    model.load_state_dict(torch.load(MODEL_PATH))
    
    # 3. Reportes de Clasificación (Sklearn)
    y_true_g, y_pred_g = evaluate_loader(model, test_loader, "TEST GLOBAL (Reales + Sintéticas)")
    evaluate_loader(model, test_real_loader, "TEST REAL (Sólo fotografías de la báscula)")
    evaluate_loader(model, test_synth_loader, "TEST SINTÉTICO (Sólo datos generados)")
    
    # 4. Matriz de Confusión
    cm = confusion_matrix(y_true_g, y_pred_g)
    plt.figure(figsize=(10, 8))
    sns.heatmap(cm, annot=True, fmt='d', cmap='Blues', xticklabels=train_dataset.classes, yticklabels=train_dataset.classes)
    plt.title('Matriz de Confusión (Test Global)')
    plt.ylabel('Etiqueta Verdadera (Real)')
    plt.xlabel('Predicción (Modelo)')
    plt.savefig('models/confusion_matrix.png')
    plt.close()
    
    # 5. Analizar Confusiones Comunes
    errores = []
    for idx, (real, pred) in enumerate(zip(y_true_g, y_pred_g)):
        if real != pred:
            path = test_dataset.samples[idx][0]
            errores.append((os.path.basename(path), train_dataset.classes[real], train_dataset.classes[pred]))
            
    print("\n--- RESUMEN GRÁFICO GUARDADO ---")
    print("- Curvas de entrenamiento: models/training_curves.png")
    print("- Matriz de confusión: models/confusion_matrix.png")
    
    if errores:
        print(f"\n--- ANÁLISIS DE ERRORES ({len(errores)} fallos sobre {len(y_true_g)} imágenes en Test) ---")
        print("Ejemplos de errores del modelo:")
        for archivo, real, pred in errores[:10]:
            origen = "REAL" if archivo.startswith("real") else "SINTÉTICO"
            print(f"[{origen}] Archivo: {archivo} -> Era un {real} pero predijo {pred}")
    else:
        print("\n¡PERFECCIÓN! El modelo clasificó correctamente el 100% del Test Set.")

if __name__ == '__main__':
    main()
