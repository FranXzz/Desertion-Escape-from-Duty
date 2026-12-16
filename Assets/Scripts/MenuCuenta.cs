using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Panel de cuenta del menu, con tres vistas separadas:
// - Login (invitado): usuario + contrasena, LOG IN, y un link para ir a crear cuenta.
// - Registro (invitado): usuario + contrasena + confirmar, SIGN UP, y un link para volver al login.
// - Cuenta (con sesion): solo el usuario, LOG OUT y BACK.
// Enter envia, Tab pasa al siguiente campo, Escape cierra. El boton principal se deshabilita
// hasta que los campos estan completos y muestra "..." mientras espera a Unity.
public class MenuCuenta : MonoBehaviour
{
    enum Vista { Login, Registro, Cuenta }

    [Header("Panel")]
    public GameObject panel;
    public RectTransform card;
    public TMP_Text titulo;
    public TMP_Text textoInfo;      // usuario logueado / reglas de contrasena
    public TMP_Text textoEstado;    // errores y avisos

    [Header("Campos")]
    public TMP_InputField usuarioInput;
    public TMP_InputField contrasenaInput;
    public TMP_InputField confirmarInput;

    [Header("Botones")]
    public Button botonPrincipal;    // LOG IN o SIGN UP segun la vista
    public Button botonCambiarModo;  // link "Don't have an account? SIGN UP" y viceversa
    public Button botonCerrarSesion;
    public Button botonVolver;       // BACK: cierra el panel

    [Header("Ojito para ver la contrasena")]
    public Sprite ojoAbierto;
    public Sprite ojoCerrado;
    public Button ojoContrasena;
    public Button ojoConfirmar;

    [Header("Menu principal")]
    public TMP_Text textoCuentaMenu; // "GUEST" o el usuario, en el boton de arriba a la derecha

    Vista vista;
    bool ocupado;
    TMP_Text labelPrincipal;
    TMP_Text labelCambiarModo;

    void OnEnable() { CuentaJugador.CuentaCambiada += AlCambiarCuenta; }
    void OnDisable() { CuentaJugador.CuentaCambiada -= AlCambiarCuenta; }

    async void Start()
    {
        if (panel) panel.SetActive(false);
        labelPrincipal = Label(botonPrincipal);
        labelCambiarModo = Label(botonCambiarModo);

        PrepararCampo(usuarioInput);
        PrepararCampo(contrasenaInput);
        PrepararCampo(confirmarInput);
        PrepararOjo(contrasenaInput, ojoContrasena);
        PrepararOjo(confirmarInput, ojoConfirmar);
        if (usuarioInput) usuarioInput.characterLimit = 20;

        botonPrincipal?.onClick.AddListener(Enviar);
        botonCambiarModo?.onClick.AddListener(() => Mostrar(vista == Vista.Login ? Vista.Registro : Vista.Login));
        botonCerrarSesion?.onClick.AddListener(CerrarSesion);
        botonVolver?.onClick.AddListener(Cerrar);

        RefrescarMenu();
        try { await CuentaJugador.Listo(); } catch (System.Exception e) { Debug.LogWarning("Cuenta sin conexion: " + e.Message); }
        RefrescarMenu();
    }

    // Lo llama el boton de cuenta del menu principal
    public void Abrir()
    {
        panel.SetActive(true);
        Mostrar(TieneCuenta ? Vista.Cuenta : Vista.Login);
    }

    public void Cerrar()
    {
        if (ocupado) return;
        panel.SetActive(false);
    }

    bool TieneCuenta => CuentaJugador.Conectado && !CuentaJugador.EsInvitado;

    void Mostrar(Vista v)
    {
        vista = v;
        bool formulario = v != Vista.Cuenta;
        bool registro = v == Vista.Registro;

        usuarioInput.gameObject.SetActive(formulario);
        contrasenaInput.gameObject.SetActive(formulario);
        confirmarInput.gameObject.SetActive(registro);
        botonPrincipal.gameObject.SetActive(formulario);
        botonCambiarModo.gameObject.SetActive(formulario);
        botonCerrarSesion.gameObject.SetActive(!formulario);

        // Al cambiar de vista se limpian las contrasenas (nunca quedan a la vista) y se ocultan otra vez
        contrasenaInput.text = "";
        confirmarInput.text = "";
        OcultarContrasena(contrasenaInput, ojoContrasena);
        OcultarContrasena(confirmarInput, ojoConfirmar);
        Estado("");

        switch (v)
        {
            case Vista.Login:
                titulo.text = "LOG IN";
                textoInfo.text = "";
                labelCambiarModo.text = "Don't have an account? <color=#FFFFFF><u>SIGN UP</u></color>";
                Layout(800, -190, -285, 0, -375, 0);
                break;
            case Vista.Registro:
                titulo.text = "CREATE ACCOUNT";
                textoInfo.text = "";
                labelCambiarModo.text = "Already have an account? <color=#FFFFFF><u>LOG IN</u></color>";
                Layout(960, -190, -285, -380, -485, 0);
                break;
            case Vista.Cuenta:
                titulo.text = "ACCOUNT";
                textoInfo.text = "Logged in as\n<size=150%><color=#FFFFFF>" + CuentaJugador.Usuario + "</color></size>\n\n<size=80%>Your best score and skin are saved to your account.</size>";
                Layout(740, 0, 0, 0, -400, -185);
                break;
        }

        ActualizarBotonPrincipal();
        if (formulario) Enfocar(string.IsNullOrEmpty(usuarioInput.text) ? usuarioInput : contrasenaInput);
    }

    // Posiciones (desde arriba de la tarjeta) de cada elemento segun la vista. Los botones van anclados abajo.
    void Layout(float alto, float yUsuario, float yContrasena, float yConfirmar, float yEstado, float yInfo)
    {
        card.sizeDelta = new Vector2(card.sizeDelta.x, alto);
        Pos(usuarioInput, yUsuario); Pos(contrasenaInput, yContrasena); Pos(confirmarInput, yConfirmar);
        Pos(textoEstado, yEstado); Pos(textoInfo, yInfo);
        textoInfo.gameObject.SetActive(yInfo != 0);
        // la tarjeta lleva arriba el icono, el titulo y la linea; BACK va montado sobre el borde de abajo
        PosAbajo(botonPrincipal, 210);
        PosAbajo(botonCambiarModo, 120);
        PosAbajo(botonCerrarSesion, 130);
        PosAbajo(botonVolver, 0);
    }

    static void Pos(Component c, float y) { if (c && y != 0) ((RectTransform)c.transform).anchoredPosition = new Vector2(0, y); }
    static void PosAbajo(Component c, float y) { if (c) ((RectTransform)c.transform).anchoredPosition = new Vector2(0, y); }

    void Update()
    {
        if (panel == null || !panel.activeInHierarchy) return;
        if (Input.GetKeyDown(KeyCode.Escape)) { Cerrar(); return; }
        if (Input.GetKeyDown(KeyCode.Tab)) Tabular(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
    }

    // ---- Envio ----

    async void Enviar()
    {
        if (ocupado || !CamposCompletos()) return;
        string usuario = usuarioInput.text.Trim();
        string contrasena = contrasenaInput.text;
        string error;

        if (vista == Vista.Registro)
        {
            error = CuentaJugador.ValidarUsuario(usuario) ?? CuentaJugador.ValidarContrasena(contrasena);
            if (error == null && confirmarInput.text != contrasena) error = "Passwords don't match.";
            if (error != null) { Estado(error, true); return; }
            Ocupar(true);
            error = await ConTiempo(CuentaJugador.Registrar(usuario, contrasena));
        }
        else
        {
            Ocupar(true);
            error = await ConTiempo(CuentaJugador.IniciarSesion(usuario, contrasena));
        }
        Ocupar(false);

        if (error != null)
        {
            Estado(error, true);
            contrasenaInput.text = ""; // practica estandar: tras un error se borra la contrasena, no el usuario
            confirmarInput.text = "";
            Enfocar(contrasenaInput);
            return;
        }
        bool eraRegistro = vista == Vista.Registro;
        Mostrar(Vista.Cuenta);
        Estado(eraRegistro ? "Account created! Welcome, " + CuentaJugador.Usuario + "." : "Welcome back, " + CuentaJugador.Usuario + "!", false, true);
    }

    // Si el servidor no contesta, el boton no puede quedar en "..." para siempre
    const int TimeoutMs = 20000;
    static async System.Threading.Tasks.Task<string> ConTiempo(System.Threading.Tasks.Task<string> tarea)
    {
        if (await System.Threading.Tasks.Task.WhenAny(tarea, System.Threading.Tasks.Task.Delay(TimeoutMs)) == tarea) return await tarea;
        return "The server is taking too long. Check your connection and try again.";
    }

    async void CerrarSesion()
    {
        if (ocupado) return;
        Ocupar(true);
        await CuentaJugador.CerrarSesion();
        Ocupar(false);
        usuarioInput.text = "";
        Mostrar(Vista.Login);
        Estado("Logged out. You are playing as a guest.", false, true);
    }

    // ---- Campos ----

    void PrepararCampo(TMP_InputField campo)
    {
        if (campo == null) return;
        campo.caretWidth = 4;
        campo.caretBlinkRate = 0.85f;
        campo.lineType = TMP_InputField.LineType.SingleLine;
        campo.onValueChanged.AddListener(_ => { ActualizarBotonPrincipal(); if (!ocupado) Estado(""); });
        campo.onSubmit.AddListener(_ => Enviar()); // Enter envia desde cualquier campo
        if (campo != usuarioInput) campo.contentType = TMP_InputField.ContentType.Password;
    }

    bool CamposCompletos()
    {
        if (string.IsNullOrWhiteSpace(usuarioInput.text) || string.IsNullOrEmpty(contrasenaInput.text)) return false;
        return vista != Vista.Registro || !string.IsNullOrEmpty(confirmarInput.text);
    }

    void ActualizarBotonPrincipal()
    {
        if (!botonPrincipal || labelPrincipal == null) return;
        botonPrincipal.interactable = !ocupado && CamposCompletos();
        string texto = vista == Vista.Registro ? "SIGN UP" : "LOG IN";
        labelPrincipal.text = ocupado ? "..." : texto;
    }

    void Tabular(bool haciaAtras)
    {
        var orden = new System.Collections.Generic.List<TMP_InputField>();
        foreach (var c in new[] { usuarioInput, contrasenaInput, confirmarInput })
            if (c && c.gameObject.activeInHierarchy) orden.Add(c);
        if (orden.Count == 0) return;
        int i = orden.FindIndex(c => c.isFocused);
        int siguiente = i < 0 ? 0 : (i + (haciaAtras ? orden.Count - 1 : 1)) % orden.Count;
        Enfocar(orden[siguiente]);
    }

    static void Enfocar(TMP_InputField campo)
    {
        if (!campo || EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(campo.gameObject);
        campo.ActivateInputField();
    }

    // ---- Ojito ----

    void PrepararOjo(TMP_InputField campo, Button ojo)
    {
        if (campo == null || ojo == null) return;
        PonerOjo(ojo, false);
        ojo.onClick.AddListener(() =>
        {
            bool ver = campo.contentType == TMP_InputField.ContentType.Password;
            campo.contentType = ver ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
            campo.ForceLabelUpdate();
            PonerOjo(ojo, ver);
        });
    }

    void OcultarContrasena(TMP_InputField campo, Button ojo)
    {
        if (!campo) return;
        campo.contentType = TMP_InputField.ContentType.Password;
        campo.ForceLabelUpdate();
        if (ojo) PonerOjo(ojo, false);
    }

    void PonerOjo(Button ojo, bool viendo)
    {
        var img = ojo.GetComponent<Image>();
        if (img) img.sprite = viendo ? ojoCerrado : ojoAbierto;
    }

    // ---- Estado ----

    void Ocupar(bool si)
    {
        ocupado = si;
        if (si) Estado("");
        ActualizarBotonPrincipal();
        if (botonCambiarModo) botonCambiarModo.interactable = !si;
        if (botonCerrarSesion) botonCerrarSesion.interactable = !si;
        if (botonVolver) botonVolver.interactable = !si;
        foreach (var c in new[] { usuarioInput, contrasenaInput, confirmarInput }) if (c) c.interactable = !si;
        if (si && botonCerrarSesion && botonCerrarSesion.gameObject.activeSelf) Label(botonCerrarSesion).text = "...";
        else if (botonCerrarSesion) Label(botonCerrarSesion).text = "LOG OUT";
    }

    void Estado(string m, bool error = false, bool exito = false)
    {
        if (!textoEstado) return;
        textoEstado.text = m;
        textoEstado.color = error ? new Color(1f, 0.45f, 0.4f)
                          : exito ? new Color(0.45f, 0.85f, 0.45f)
                          : new Color(0.93f, 0.91f, 0.875f);
    }

    void AlCambiarCuenta()
    {
        if (this == null) return;
        RefrescarMenu();
    }

    void RefrescarMenu()
    {
        if (textoCuentaMenu) textoCuentaMenu.text = CuentaJugador.NombreVisible.ToUpper();
    }

    static TMP_Text Label(Button b)
    {
        if (!b) return null;
        var l = b.transform.Find("Label");
        return l ? l.GetComponent<TMP_Text>() : b.GetComponentInChildren<TMP_Text>();
    }
}
