using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Pantalla Customization del menú: elegir el personaje. La elección se guarda en PlayerPrefs
// y PlayerSkin la aplica al empezar la partida.
public class MenuCustomization : MonoBehaviour
{
    public Button[] botonesSkin;     // uno por skin, en el mismo orden que PlayerSkin.skins
    public TMP_Text textoElegida;    // "SELECTED: ..."
    public string[] nombres = { "SOLDIER", "SWAT" };
    public Color colorElegido = new Color(1f, 0.75f, 0.2f, 1f);
    public Color colorNormal = Color.white;

    void OnEnable() { Refrescar(); }

    public void Elegir(int indice)
    {
        PlayerSkin.Elegida = indice;
        Refrescar();
    }

    void Refrescar()
    {
        int elegida = PlayerSkin.Elegida;
        if (botonesSkin != null)
            for (int i = 0; i < botonesSkin.Length; i++)
                if (botonesSkin[i] != null && botonesSkin[i].targetGraphic != null)
                    botonesSkin[i].targetGraphic.color = i == elegida ? colorElegido : colorNormal;
        if (textoElegida != null && elegida >= 0 && elegida < nombres.Length)
            textoElegida.text = "SELECTED: " + nombres[elegida];
    }
}
