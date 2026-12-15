using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] GameObject pauseMenu;
    private MovementControlls movementControlls; 


    void Start() 
    {
        movementControlls = GameObject.FindObjectOfType<MovementControlls>();
    }

    public void Pause()
    {
        if (movementControlls.isGameOver==false) //compruebo si el jugador esta muerto para que no pueda pausar
        {
            pauseMenu.SetActive(true);
            SoltarSeleccion();
            Time.timeScale = 0f;
            AudioListener.pause = true; //pausa todo el audio
        }



    }

    public void ResumeGame()
    {
        if (movementControlls.isGameOver == false) //compruebo si el jugador esta muerto para que no pueda pausar
        {

        pauseMenu.SetActive(false);
        SoltarSeleccion(); // si RESUME queda seleccionado, Espacio (saltar) lo vuelve a apretar
        Time.timeScale = 1f;
        AudioListener.pause = false; //reanuda todo el audio

        }
    }

    public void Home()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false; //reanuda todo el audio
        SceneManager.LoadScene("Menu");
    }


    public void GoToMainMenu() //volver al menu desde el MENU DE GAME OVER
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene("Menu"); // Carga la escena del menú
    }

 public void TryAgain() //JUGAR OTRA PARTIDA DESDE EL MENU DE GAME OVER
{
    Time.timeScale = 1f; // ¡Importante!
    SceneManager.LoadScene("Game"); // Reinicia todo desde cero
}


    static void SoltarSeleccion()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }
}
