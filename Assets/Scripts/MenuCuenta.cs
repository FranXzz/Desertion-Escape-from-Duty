using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pantalla de cuenta del menu: iniciar sesion, registrarse, seguir como invitado o cerrar sesion.
public class MenuCuenta : MonoBehaviour
{
    [Header("Panel de login")]
    public GameObject panel;
    public TMP_InputField usuarioInput;
    public TMP_InputField contrasenaInput;
    public TMP_InputField confirmarInput; // solo se muestra al registrarse
    public TMP_Text textoEstado;     // errores y avisos
    public Button botonEntrar;
    public Button botonRegistrar;
    public Button botonInvitado;     // cierra el panel y sigue como invitado
    public Button botonCerrarSesion; // solo visible con cuenta

    [Header("Ojito para ver la contrasena")]
    public Sprite ojoAbierto;
    public Sprite ojoCerrado;
    public Button ojoContrasena;
    public Button ojoConfirmar;

    [Header("Menu principal")]
    public TMP_Text textoCuentaMenu; // "GUEST" o el usuario, al lado del boton de cuenta

    bool ocupado;
    bool modoRegistro; // el primer SIGN UP muestra el campo de confirmar; el segundo crea la cuenta

    void OnEnable() { CuentaJugador.CuentaCambiada += Refrescar; }
    void OnDisable() { CuentaJugador.CuentaCambiada -= Refrescar; }

    async void Start()
    {
        if (panel != null) panel.SetActive(false);
        PrepararContrasena(contrasenaInput, ojoContrasena);
        PrepararContrasena(confirmarInput, ojoConfirmar);
        if (usuarioInput) usuarioInput.caretWidth = 4;
        botonEntrar?.onClick.AddListener(Entrar);
        botonRegistrar?.onClick.AddListener(Registrar);
        botonInvitado?.onClick.AddListener(Cerrar);
        botonCerrarSesion?.onClick.AddListener(CerrarSesion);
        Refrescar();
        try { await CuentaJugador.Listo(); } catch (System.Exception e) { Debug.LogWarning("Cuenta sin conexion: " + e.Message); }
        Refrescar();
    }

    // Lo llama el boton CUENTA del menu
    public void Abrir()
    {
        Estado("");
        if (contrasenaInput != null) contrasenaInput.text = "";
        if (confirmarInput != null) confirmarInput.text = "";
        ModoRegistro(false);
        Refrescar();
        panel.SetActive(true);
    }

    public void Cerrar() => panel.SetActive(false);

    async void Entrar()
    {
        if (ocupado) return;
        if (modoRegistro) { ModoRegistro(false); Estado(""); }
        Ocupar(true, "Logging in...");
        string error = await CuentaJugador.IniciarSesion(usuarioInput.text, contrasenaInput.text);
        Ocupar(false, error ?? "");
        if (error == null) Cerrar();
    }

    async void Registrar()
    {
        if (ocupado) return;
        if (!modoRegistro)
        {
            ModoRegistro(true);
            Estado("Confirm your password and press SIGN UP again.");
            return;
        }
        if (confirmarInput != null && confirmarInput.text != contrasenaInput.text)
        {
            Estado("Passwords don't match.");
            return;
        }
        Ocupar(true, "Creating account...");
        string error = await CuentaJugador.Registrar(usuarioInput.text.Trim(), contrasenaInput.text);
        Ocupar(false, error ?? "");
        if (error == null) Cerrar();
    }

    async void CerrarSesion()
    {
        if (ocupado) return;
        Ocupar(true, "Logging out...");
        await CuentaJugador.CerrarSesion();
        Ocupar(false, "Logged out. You are playing as a guest.");
    }

    void ModoRegistro(bool si)
    {
        modoRegistro = si;
        if (confirmarInput) confirmarInput.gameObject.SetActive(si);
    }

    // Campo de contrasena: cursor visible que titila, y el ojito alterna entre ver y ocultar lo escrito.
    void PrepararContrasena(TMP_InputField campo, Button ojo)
    {
        if (campo == null) return;
        campo.contentType = TMP_InputField.ContentType.Password;
        campo.caretWidth = 4;
        campo.caretBlinkRate = 0.85f;
        if (ojo == null) return;
        PonerOjo(ojo, false);
        ojo.onClick.AddListener(() =>
        {
            bool ver = campo.contentType == TMP_InputField.ContentType.Password;
            campo.contentType = ver ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
            campo.ForceLabelUpdate();
            PonerOjo(ojo, ver);
        });
    }

    void PonerOjo(Button ojo, bool viendo)
    {
        var img = ojo.GetComponent<Image>();
        if (img) img.sprite = viendo ? ojoCerrado : ojoAbierto;
    }

    void Ocupar(bool si, string mensaje)
    {
        ocupado = si;
        Estado(mensaje);
        if (botonEntrar) botonEntrar.interactable = !si;
        if (botonRegistrar) botonRegistrar.interactable = !si;
        if (botonCerrarSesion) botonCerrarSesion.interactable = !si;
    }

    void Estado(string m) { if (textoEstado) textoEstado.text = m; }

    void Refrescar()
    {
        if (this == null) return;
        bool invitado = !CuentaJugador.Conectado || CuentaJugador.EsInvitado;
        if (textoCuentaMenu) textoCuentaMenu.text = invitado ? "GUEST" : CuentaJugador.Usuario.ToUpper();
        if (botonCerrarSesion) botonCerrarSesion.gameObject.SetActive(!invitado);
        if (usuarioInput && !invitado) usuarioInput.text = CuentaJugador.Usuario;
    }
}
