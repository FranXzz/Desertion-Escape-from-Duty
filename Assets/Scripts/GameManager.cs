using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro; 
using UnityEngine.SceneManagement;


public class GameManager : MonoBehaviour
{
    private GameObject player;
    public TextMeshProUGUI uiDistance;
    public TextMeshProUGUI uiPuntaje;
    public GameObject GameOverMenu;
    public TextMeshProUGUI uiRecord; // texto de record en el menu de game over (opcional)

    // Referencia al script de PauseMenu
    [SerializeField] public PauseMenu pauseMenuScript;

    // Los metros se acumulan (en vez de leer la posicion) para que el power-up de doble de metros pueda multiplicarlos.
    [HideInInspector] public float multiplicadorMetros = 1f;
    const float MultiplicadorMax = 4f; // tope: la bebida x4. Solo se aceptan x1, x2 y x4 (ver MultiplicadorValido)
    // double: un float deja de sumar de a poco pasados los millones y el contador se congela.
    private double metros = 0d;
    public TextMeshProUGUI uiDogTags; // "+123" en el menu de game over (opcional)
    private bool terminado;
    private int dogTagsGanadas;
    private float ultimoZ;
    // Clamp antes de convertir: si no, pasado int.MaxValue el valor desborda.
    public int Metros { get { return (int)System.Math.Round(System.Math.Min(System.Math.Max(metros, 0d), (double)int.MaxValue)); } }

    // Cualquier valor raro (editado a mano, NaN, gigante) se redondea hacia abajo a x1, x2 o x4.
    static float MultiplicadorValido(float m)
    {
        if (m >= MultiplicadorMax) return MultiplicadorMax;
        if (m >= 2f) return 2f;
        return 1f;
    }

    void Start()
    {
        player = GameObject.Find("Player");
        ultimoZ = player.transform.position.z;
        Servidor.IniciarPartida(); // el servidor anota cuando empezo, para validar los metros al final
    }

    // Update is called once per frame
    void Update()
    {
        // F en la pantalla de Game Over: otra partida al toque, igual que el boton Retry
        if (GameOverMenu != null && GameOverMenu.activeInHierarchy && Input.GetKeyDown(KeyCode.F) && pauseMenuScript != null)
        {
            pauseMenuScript.TryAgain();
            return;
        }

        float z = player.transform.position.z;
        if (z > ultimoZ && Time.timeScale > 0f) metros += (double)(z - ultimoZ) * MultiplicadorValido(multiplicadorMetros);
        ultimoZ = z;
        int distance = Metros;

        uiDistance.text = distance + "<size=55%> m</size>";
        uiPuntaje.text = distance + "<size=50%> m</size>";

        //uiPuntaje.text = (distance * 3.14).ToString("0.00") + " points"; // Multiplica la distancia por 100 y lo convierte a string

        if (Input.GetKeyDown(KeyCode.Escape) && !Keybinds.Ocupado) // Esc cancela la captura en KEYBINDS: que no pause/despause
        {
            // Si el juego no no esta pausado, pausar el juego, sino, reanudarlo
            if (Time.timeScale == 1f) // Si el juego esta en marcha
            {
                pauseMenuScript.Pause(); // Llama al metodo de pausa desde el script de PauseMenu
            }
            else // Si el juego est� pausado
            {
                pauseMenuScript.ResumeGame(); // Llama al metodo de reanudar el juego
            }
        }

    }

    public void GameOver() //metodo para el game over
    {
        int currentScore = Metros;
        int highScore = PlayerPrefs.GetInt("HighScore", 0);
        bool newRecord = currentScore > highScore;

        if (currentScore > highScore)
        {
            PlayerPrefs.SetInt("HighScore", currentScore);
            highScore = currentScore;
        }


        // Dog tags por los metros del contador, con x2/x4 incluidos (una sola vez por partida). Se suman aca para mostrarlas
        // al toque; el servidor hace la misma cuenta al validar la partida y su saldo pisa a este.
        if (!terminado) { terminado = true; dogTagsGanadas = DogTags.Recompensa(currentScore); DogTags.Sumar(dogTagsGanadas); }
        if (uiDogTags != null) uiDogTags.text = "+" + MenuCustomization.Formato(dogTagsGanadas);

        LeaderboardManager leaderboard = FindObjectOfType<LeaderboardManager>();
        if (leaderboard != null) _ = leaderboard.SendScore(currentScore);
        else _ = NubeJugador.Guardar();


        if (uiRecord != null)
            uiRecord.text = newRecord ? "<color=#F2A33A>NEW RECORD!</color>" : "BEST  " + highScore + " m";

        GameOverMenu.SetActive(true);

    }


}
