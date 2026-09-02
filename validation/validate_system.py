import sys
import os

def calculate_error(real_val, measured_val):
    abs_err = abs(real_val - measured_val)
    pct_err = (abs_err / real_val * 100.0) if real_val > 0 else 0.0
    return round(abs_err, 3), round(pct_err, 2)

def run_validation_test(real_largo_cm, real_ancho_cm, real_vol_cm3, real_weight_g,
                        calc_largo_cm, calc_ancho_cm, calc_vol_cm3, calc_weight_g):
    """
    PARTE 15 — PRUEBA Y VALIDACIÓN REAL DEL SISTEMA
    Compara lecturas de referencia (medidas reales con calibrador y báscula directa)
    contra los valores calculados por visión por computadora y OCR de cámara.
    """
    err_largo_abs, err_largo_pct = calculate_error(real_largo_cm, calc_largo_cm)
    err_ancho_abs, err_ancho_pct = calculate_error(real_ancho_cm, calc_ancho_cm)
    err_vol_abs, err_vol_pct = calculate_error(real_vol_cm3, calc_vol_cm3)
    err_weight_abs, err_weight_pct = calculate_error(real_weight_g, calc_weight_g)

    report = f"""
======================================================================
               informe de validación real del sistema
======================================================================
1. LARGO DEL HUEVO:
   - Real (Calibrador): {real_largo_cm:.2f} cm
   - OpenCV Detectado: {calc_largo_cm:.2f} cm
   - Error Absoluto:   {err_largo_abs:.2f} cm
   - Error Porcentual: {err_largo_pct:.2f}%

2. ANCHO DEL HUEVO:
   - Real (Calibrador): {real_ancho_cm:.2f} cm
   - OpenCV Detectado: {calc_ancho_cm:.2f} cm
   - Error Absoluto:   {err_ancho_abs:.2f} cm
   - Error Porcentual: {err_ancho_pct:.2f}%

3. VOLUMEN APROXIMADO:
   - Real Referencia:  {real_vol_cm3:.2f} cm³
   - Calculado Discos: {calc_vol_cm3:.2f} cm³
   - Error Absoluto:   {err_vol_abs:.2f} cm³
   - Error Porcentual: {err_vol_pct:.2f}%

4. PESO DE LA BÁSCULA:
   - Peso Real Báscula: {real_weight_g:.1f} g
   - Peso Detectado Cam: {calc_weight_g:.1f} g
   - Error Absoluto:    {err_weight_abs:.1f} g
   - Error Porcentual:  {err_weight_pct:.2f}%
======================================================================
"""
    print(report)
    return {
        "largo_err_pct": err_largo_pct,
        "ancho_err_pct": err_ancho_pct,
        "vol_err_pct": err_vol_pct,
        "weight_err_pct": err_weight_pct
    }

if __name__ == "__main__":
    print("[TEST] Ejecutando prueba de demostracion con datos de validacion...")
    run_validation_test(
        real_largo_cm=5.80, real_ancho_cm=4.40, real_vol_cm3=58.2, real_weight_g=58.7,
        calc_largo_cm=5.78, calc_ancho_cm=4.39, calc_vol_cm3=57.9, calc_weight_g=58.6
    )
