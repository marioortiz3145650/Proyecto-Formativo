import sys
import os
import cv2
import torch
import json
import numpy as np
from torchvision import transforms
from PIL import Image

# Import the model
sys.path.append(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from models.digit_model import DigitCNN

def main():
    if len(sys.argv) < 2:
        print("Uso: python diagnostico_local.py <ruta_imagen>")
        return

    img_path = sys.argv[1]
    if not os.path.exists(img_path):
        print(f"No se encontró la imagen: {img_path}")
        return

    # Load image
    img = cv2.imread(img_path)
    if img is None:
        print("Error leyendo imagen.")
        return

    # Scale image down if it's too large to fit on screen
    h, w = img.shape[:2]
    max_dim = 1000
    if max(w, h) > max_dim:
        scale = max_dim / max(w, h)
        img = cv2.resize(img, (int(w * scale), int(h * scale)))

    # Ask user to select ROI
    print("Seleccione el ROI de la pantalla de la báscula y presione ENTER o ESPACIO.")
    r = cv2.selectROI("Seleccion Manual de ROI (Enter para confirmar, C para cancelar)", img, False, False)
    cv2.destroyWindow("Seleccion Manual de ROI (Enter para confirmar, C para cancelar)")

    if r[2] == 0 or r[3] == 0:
        print("No se seleccionó ningún ROI.")
        return

    x, y, w, h = int(r[0]), int(r[1]), int(r[2]), int(r[3])
    roi = img[y:y+h, x:x+w]

    print("Cargando modelo...")
    device = torch.device("cpu")
    base_dir = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    model_path = os.path.join(base_dir, "models", "digit_model.pth")
    meta_path = os.path.join(base_dir, "models", "digit_model_meta.json")

    if not os.path.exists(model_path):
        print("Modelo no encontrado.")
        return

    with open(meta_path, 'r') as f:
        meta = json.load(f)
    
    classes = meta['classes']
    model = DigitCNN(num_classes=len(classes)).to(device)
    model.load_state_dict(torch.load(model_path, map_location=device))
    model.eval()
    
    transform = transforms.Compose([
        transforms.Resize((32, 32)),
        transforms.ToTensor(),
        transforms.Normalize(meta['mean'], meta['std'])
    ])

    # Preprocess ROI
    gray = cv2.cvtColor(roi, cv2.COLOR_BGR2GRAY)
    thresh = cv2.adaptiveThreshold(gray, 255, cv2.ADAPTIVE_THRESH_GAUSSIAN_C, cv2.THRESH_BINARY_INV, 21, 10)
    
    kernel = cv2.getStructuringElement(cv2.MORPH_RECT, (4, 8))
    morph = cv2.morphologyEx(thresh, cv2.MORPH_CLOSE, kernel)
    
    contours_morph, _ = cv2.findContours(morph, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
    
    valid_digits = []
    roi_h, roi_w = roi.shape[:2]
    
    for c in contours_morph:
        bx, by, bw, bh = cv2.boundingRect(c)
        if bw < 5 or bh < 15 or bh < bw * 1.2 or bh > roi_h * 0.95 or bw > roi_w * 0.5:
            continue
            
        digit_crop = thresh[by:by+bh, bx:bx+bw]
        kernel_clean = np.ones((2,2), np.uint8)
        digit_clean = cv2.morphologyEx(digit_crop, cv2.MORPH_OPEN, kernel_clean)
        
        if cv2.countNonZero(digit_clean) < (bw * bh * 0.15):
            continue
            
        pad = 4
        padded = cv2.copyMakeBorder(digit_clean, pad, pad, pad, pad, cv2.BORDER_CONSTANT, value=0)
        pil_img = Image.fromarray(padded)
        valid_digits.append((pil_img, (bx, by, bw, bh)))

    # Sort left to right
    valid_digits.sort(key=lambda x: x[1][0])
    
    print(f"Se encontraron {len(valid_digits)} contornos potenciales.")

    # Predict
    out_img = roi.copy()
    out_img = cv2.resize(out_img, (out_img.shape[1] * 2, out_img.shape[0] * 2))
    final_weight_str = ""

    for d_idx, (b, (dx, dy, dw, dh)) in enumerate(valid_digits):
        t_img = transform(b).unsqueeze(0).to(device)
        with torch.no_grad():
            out = model(t_img)
            probs = torch.nn.functional.softmax(out, dim=1)
            conf, pred = torch.max(probs, 1)
            
            conf_val = conf.item()
            pred_class = classes[pred.item()]
            
            color = (0, 255, 0) if conf_val > 0.40 else (0, 0, 255)
            
            cv2.rectangle(out_img, (dx*2, dy*2), ((dx+dw)*2, (dy+dh)*2), color, 2)
            cv2.putText(out_img, f"{pred_class}({conf_val*100:.0f}%)", (dx*2, dy*2 - 5), cv2.FONT_HERSHEY_SIMPLEX, 0.5, color, 1)
            
            if conf_val > 0.40:
                final_weight_str += pred_class
                
    cv2.putText(out_img, f"Peso Reconstruido: {final_weight_str} g", (10, 25), cv2.FONT_HERSHEY_SIMPLEX, 0.7, (255, 255, 255), 2)
    
    cv2.imshow("Diagnostico", out_img)
    print("Inferencia completada. Presione cualquier tecla en la ventana de imagen para salir.")
    cv2.waitKey(0)
    cv2.destroyAllWindows()

if __name__ == "__main__":
    main()
