import os
import sys
import argparse
import cv2

BASE_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.append(BASE_DIR)

from ml.inference import DigitPredictor

def predict():
    parser = argparse.ArgumentParser(description="Probar predicción manual de un dígito individual")
    parser.add_argument("--image", type=str, required=True, help="Ruta de la imagen de prueba")
    parser.add_argument("--model", type=str, default=os.path.join(BASE_DIR, "models", "digit_model.pt"))
    args = parser.parse_args()

    if not os.path.exists(args.image):
        print(f"❌ Imagen no encontrada: {args.image}")
        return

    predictor = DigitPredictor(args.model)
    if not predictor.is_available:
        print("⚠️ Modelo PyTorch no disponible.")
        return

    img = cv2.imread(args.image)
    if img is None:
        print("❌ Error al leer la imagen.")
        return

    char, conf = predictor.predict_single_char(img)
    print(f"🔍 Resultado de Inferencia:")
    print(f"   Dígito reconocido: {char}")
    print(f"   Confianza: {conf * 100.0:.2f}% ({conf:.4f})")

if __name__ == "__main__":
    predict()
