import os
import cv2
import numpy as np

base_dir = "data/dataset_real"
classes = [str(i) for i in range(10)]

total_files = 0
corrupt_files = []
shapes = set()
class_counts = {}

preview_rows = []

for c in classes:
    c_dir = os.path.join(base_dir, c)
    if not os.path.isdir(c_dir):
        class_counts[c] = 0
        continue
        
    files = [f for f in os.listdir(c_dir) if f.lower().endswith(('.jpg', '.png'))]
    class_counts[c] = len(files)
    total_files += len(files)
    
    samples = []
    
    for f in files:
        f_path = os.path.join(c_dir, f)
        img = cv2.imread(f_path)
        if img is None:
            corrupt_files.append(f_path)
        else:
            shapes.add(img.shape)
            if len(samples) < 10:
                samples.append(img)
                
    if len(samples) > 0:
        while len(samples) < 10:
            samples.append(np.zeros((32, 32, 3), dtype=np.uint8))
        
        row_img = np.hstack(samples)
        label_block = np.ones((32, 32, 3), dtype=np.uint8) * 50
        cv2.putText(label_block, c, (10, 22), cv2.FONT_HERSHEY_SIMPLEX, 0.8, (255, 255, 255), 2)
        full_row = np.hstack([label_block, row_img])
        preview_rows.append(full_row)

print("--- REPORTE DE DATASET REAL ---")
for c in classes:
    print(f"Clase {c}: {class_counts[c]} imágenes")

print(f"\nTotal imágenes: {total_files}")
print(f"Archivos corruptos: {len(corrupt_files)}")
print(f"Formatos/Resoluciones detectadas: {shapes}")

if corrupt_files:
    print("\nArchivos corruptos (Muestra):")
    for cf in corrupt_files[:10]:
        print(f"- {cf}")

if total_files > 0:
    vals = [v for k,v in class_counts.items()]
    non_zero = [v for v in vals if v > 0]
    if non_zero:
        max_c = max(class_counts, key=class_counts.get)
        min_c = min({k:v for k,v in class_counts.items() if v>0}, key={k:v for k,v in class_counts.items() if v>0}.get)
        print(f"\nBalance:")
        print(f"Mayor cantidad: {max(non_zero)} (Clase {max_c})")
        print(f"Menor cantidad: {min(non_zero)} (Clase {min_c})")
        
if preview_rows:
    grid = np.vstack(preview_rows)
    grid_large = cv2.resize(grid, (0,0), fx=2.5, fy=2.5, interpolation=cv2.INTER_NEAREST)
    cv2.imwrite("preview_clases.jpg", grid_large)
    print("\n=> Vista previa generada en 'preview_clases.jpg'")
