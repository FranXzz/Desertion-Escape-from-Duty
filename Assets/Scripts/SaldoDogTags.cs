using TMPro;
using UnityEngine;

// Muestra el saldo de dog tags (ej. "10,000") en un texto, al lado del icono de arriba a la derecha.
// Se actualiza solo al ganar, comprar o cambiar de cuenta.
public class SaldoDogTags : MonoBehaviour
{
    public TMP_Text texto; // vacio = el TMP_Text de este mismo objeto

    void OnEnable()
    {
        if (texto == null) texto = GetComponent<TMP_Text>();
        DogTags.Cambio += Refrescar;
        CuentaJugador.CuentaCambiada += Refrescar;
        Refrescar();
    }

    void OnDisable()
    {
        DogTags.Cambio -= Refrescar;
        CuentaJugador.CuentaCambiada -= Refrescar;
    }

    void Refrescar()
    {
        if (this == null || texto == null) return;
        texto.text = MenuCustomization.Formato(DogTags.Saldo);
    }
}
