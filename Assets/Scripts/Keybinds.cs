using System;
using System.Collections.Generic;
using UnityEngine;

// Acciones reasignables del juego. Para sumar una mecanica nueva: agregar el valor aca y una linea en
// Keybinds.Definiciones (nombre en pantalla + teclas por defecto). El menu KEYBINDS la muestra solo.
public enum AccionJuego
{
    Forward,
    Left,
    Right,
    Jump,
    Slide,
    Grenade,
}

// Capa propia de bindings sobre el Input Manager viejo (el proyecto no usa el Input System nuevo).
// Cada accion tiene dos teclas (primaria y secundaria); se guardan en PlayerPrefs, que en WebGL va a IndexedDB.
public static class Keybinds
{
    public const int Slots = 2;

    public struct Definicion
    {
        public AccionJuego accion;
        public string nombre;
        public KeyCode primaria, secundaria;
        public Definicion(AccionJuego a, string n, KeyCode p, KeyCode s) { accion = a; nombre = n; primaria = p; secundaria = s; }
    }

    // Orden = orden en el menu. Forward y Jump saltan los dos (el runner avanza solo), asi se conservan W, flecha arriba y Espacio.
    public static readonly Definicion[] Definiciones =
    {
        new Definicion(AccionJuego.Forward, "FORWARD",        KeyCode.W,         KeyCode.UpArrow),
        new Definicion(AccionJuego.Left,    "LEFT",           KeyCode.A,         KeyCode.LeftArrow),
        new Definicion(AccionJuego.Right,   "RIGHT",          KeyCode.D,         KeyCode.RightArrow),
        new Definicion(AccionJuego.Jump,    "JUMP",           KeyCode.Space,     KeyCode.None),
        new Definicion(AccionJuego.Slide,   "SLIDE",          KeyCode.S,         KeyCode.DownArrow),
        new Definicion(AccionJuego.Grenade, "THROW GRENADE",  KeyCode.E,         KeyCode.None),
    };

    // Teclas que no se pueden asignar: Escape cancela la captura (y pausa el juego).
    public static bool Reservada(KeyCode k) => k == KeyCode.Escape;

    public static event Action Cambio;

    const string Prefijo = "kb_";
    static Dictionary<AccionJuego, KeyCode[]> teclas;

    // Mientras el menu espera una tecla (y el frame en que la recibe) el juego no lee acciones
    // ni Escape, para que la tecla elegida no salte ni pause.
    static bool escuchando;
    static int bloqueadoHastaFrame = -1;
    public static bool Escuchando
    {
        get => escuchando;
        set { if (escuchando && !value) bloqueadoHastaFrame = Time.frameCount; escuchando = value; }
    }
    public static bool Ocupado => escuchando || Time.frameCount <= bloqueadoHastaFrame;

    static void Asegurar()
    {
        if (teclas != null) return;
        teclas = new Dictionary<AccionJuego, KeyCode[]>();
        foreach (var d in Definiciones)
        {
            var par = new[] { d.primaria, d.secundaria };
            string guardado = PlayerPrefs.GetString(Prefijo + d.accion, null);
            if (!string.IsNullOrEmpty(guardado))
            {
                var partes = guardado.Split(',');
                for (int i = 0; i < Slots && i < partes.Length; i++)
                    if (Enum.TryParse(partes[i], out KeyCode k) && !Reservada(k)) par[i] = k;
            }
            teclas[d.accion] = par;
        }
    }

    public static KeyCode Get(AccionJuego a, int slot) { Asegurar(); return teclas[a][slot]; }

    public static bool Down(AccionJuego a)
    {
        if (Ocupado) return false;
        Asegurar();
        var p = teclas[a];
        return (p[0] != KeyCode.None && Input.GetKeyDown(p[0])) || (p[1] != KeyCode.None && Input.GetKeyDown(p[1]));
    }

    public static bool Held(AccionJuego a)
    {
        if (Ocupado) return false;
        Asegurar();
        var p = teclas[a];
        return (p[0] != KeyCode.None && Input.GetKey(p[0])) || (p[1] != KeyCode.None && Input.GetKey(p[1]));
    }

    // Asigna la tecla. Si ya estaba en otro lugar, se hace swap: ese lugar recibe la tecla que tenia este slot.
    // Devuelve la definicion que perdio la tecla (o null si no hubo conflicto).
    public static Definicion? Set(AccionJuego a, int slot, KeyCode k)
    {
        Asegurar();
        if (Reservada(k)) return null;
        KeyCode anterior = teclas[a][slot];
        if (anterior == k) return null;
        Definicion? afectada = null;
        if (k != KeyCode.None)
            foreach (var d in Definiciones)
                for (int s = 0; s < Slots; s++)
                    if ((d.accion != a || s != slot) && teclas[d.accion][s] == k)
                    {
                        teclas[d.accion][s] = anterior;
                        if (d.accion != a) afectada = d;
                    }
        teclas[a][slot] = k;
        Guardar();
        return afectada;
    }

    public static void ResetDefaults()
    {
        Asegurar();
        foreach (var d in Definiciones) { teclas[d.accion][0] = d.primaria; teclas[d.accion][1] = d.secundaria; }
        Guardar();
    }

    static void Guardar()
    {
        foreach (var d in Definiciones)
            PlayerPrefs.SetString(Prefijo + d.accion, teclas[d.accion][0] + "," + teclas[d.accion][1]);
        PlayerPrefs.Save(); // en WebGL sin Save explicito no se escribe a IndexedDB
        Cambio?.Invoke();
    }

    // Formato para la nube: "Forward=W,UpArrow;Left=A,LeftArrow;..."
    public static string Exportar()
    {
        Asegurar();
        var sb = new System.Text.StringBuilder();
        foreach (var d in Definiciones)
            sb.Append(d.accion).Append('=').Append(teclas[d.accion][0]).Append(',').Append(teclas[d.accion][1]).Append(';');
        return sb.ToString();
    }

    // Aplica lo que vino de la cuenta. Las acciones que no figuren (mecanicas nuevas) quedan como estaban.
    public static void Importar(string s)
    {
        if (string.IsNullOrEmpty(s)) return;
        foreach (var parte in s.Split(';'))
        {
            int eq = parte.IndexOf('=');
            if (eq <= 0 || !Enum.TryParse(parte.Substring(0, eq), out AccionJuego a)) continue;
            PlayerPrefs.SetString(Prefijo + a, parte.Substring(eq + 1));
        }
        PlayerPrefs.Save();
        teclas = null; // se relee de PlayerPrefs (y se validan las teclas)
        Cambio?.Invoke();
    }

    public static string Nombre(KeyCode k)
    {
        switch (k)
        {
            case KeyCode.None: return "---";
            case KeyCode.UpArrow: return "UP";
            case KeyCode.DownArrow: return "DOWN";
            case KeyCode.LeftArrow: return "LEFT";
            case KeyCode.RightArrow: return "RIGHT";
            case KeyCode.Return: return "ENTER";
            case KeyCode.KeypadEnter: return "NUM ENTER";
            case KeyCode.LeftShift: return "L SHIFT";
            case KeyCode.RightShift: return "R SHIFT";
            case KeyCode.LeftControl: return "L CTRL";
            case KeyCode.RightControl: return "R CTRL";
            case KeyCode.LeftAlt: return "L ALT";
            case KeyCode.RightAlt: return "R ALT";
            case KeyCode.BackQuote: return "`";
            case KeyCode.Minus: return "-";
            case KeyCode.Equals: return "=";
            case KeyCode.Comma: return ",";
            case KeyCode.Period: return ".";
            case KeyCode.Slash: return "/";
            case KeyCode.Backslash: return "\\";
            case KeyCode.Semicolon: return ";";
            case KeyCode.Quote: return "'";
            case KeyCode.LeftBracket: return "[";
            case KeyCode.RightBracket: return "]";
        }
        string n = k.ToString();
        if (n.StartsWith("Alpha")) return n.Substring(5);
        if (n.StartsWith("Keypad")) return "NUM " + n.Substring(6).ToUpperInvariant();
        return n.ToUpperInvariant();
    }

    // Teclas de teclado que se pueden capturar (sin mouse ni joystick).
    static KeyCode[] capturables;
    public static KeyCode[] Capturables
    {
        get
        {
            if (capturables != null) return capturables;
            var l = new List<KeyCode>();
            foreach (KeyCode k in Enum.GetValues(typeof(KeyCode)))
            {
                if (k == KeyCode.None || (k >= KeyCode.Mouse0 && k <= KeyCode.Mouse6) || k >= KeyCode.JoystickButton0) continue;
                if (!l.Contains(k)) l.Add(k);
            }
            capturables = l.ToArray();
            return capturables;
        }
    }
}
