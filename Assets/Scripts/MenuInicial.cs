using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuInicial : MonoBehaviour
{

    public MovementControlls movementController;  // INSTANCIA DEL MOVEMENT PLAYER

    [SerializeField] private TextMeshProUGUI uiMejorPuntaje; // TXT DE MEJOR PUNTAJE AL EDITOR
    [SerializeField] private GameObject botonSalir; // en la web Application.Quit no hace nada: se oculta

    void Start()
    {
        if (botonSalir != null && Application.platform == RuntimePlatform.WebGLPlayer) botonSalir.SetActive(false);

        // Cargar el mejor puntaje al iniciar el menu
        int highScore = PlayerPrefs.GetInt("HighScore", 0);
        uiMejorPuntaje.text = "<color=#9AA0A6>BEST</color>   " + highScore + " m";
    }


    public void Jugar()
    {
        SceneManager.LoadScene("Game");
        // Encuentra el objeto con el script MovementControlls
        MovementControlls movementController = FindObjectOfType<MovementControlls>();

        // Si se encuentra el objeto, llama a su metodo RestartGame
        if (movementController != null)
        {
            movementController.RestartGame();
        }


    }

    public void Salir()
    {
        Application.Quit();
    }


}
