using System;
using System.Collections.Generic;
using UnityEngine;

// Moneda del juego: las dog tags. Se ganan al terminar cada partida segun los metros recorridos
// y se gastan en la tienda de skins (CUSTOMIZATION).
//
// Recompensa = 34 * (km del contador)^1.3, con tope de 3000 por partida. Usa los metros del CONTADOR, asi que
// las latas x2/x4 tambien multiplican la moneda (la calibracion ya cuenta su aporte promedio).
//   1.000 m ->   34   |  2.000 m ->   83   |  5.000 m ->  275
//  10.000 m ->  678   | 20.000 m -> 1670   | ~31.400 m o mas -> 3000 (tope)
// 10.000 m en una partida (678) dan mas que dos de 5.000 m (550), sin que se dispare.
//
// La billetera de verdad la lleva el servidor (Cloud Code "Partida", ver Servidor.cs): calcula y suma las dog tags
// de cada partida validada y cobra las compras. Aca queda una copia local (PlayerPrefs "Billetera") para mostrarla
// y para jugar sin conexion; cada respuesta del servidor la pisa (AplicarServidor).
// Si el script no esta publicado, funciona como antes: local + Cloud Save comun (NubeJugador).
// "BilleteraDueno" guarda el PlayerId al que pertenecen, para no mezclar cuentas en la misma PC.
public static class DogTags
{
    public const int SaldoInicial = 10000;   // por ahora todas las cuentas arrancan con 10.000
    public const float Factor = 34f;
    public const float Exponente = 1.3f;
    public const int TopePorPartida = 3000;

    const string ClaveLocal = "Billetera";
    const string ClaveDueno = "BilleteraDueno";

    [Serializable]
    public class Datos
    {
        public int saldo = SaldoInicial;
        public List<int> skins = new List<int> { 0 }; // indices de PlayerSkin.skins que posee (0 = default, siempre)
        public int version;                           // sube con cada cambio: gana la copia mas nueva
    }

    // Se dispara cuando cambia el saldo o las skins, para refrescar la UI.
    public static event Action Cambio;

    static Datos datos;
    static Datos D { get { if (datos == null) datos = Leer(); return datos; } }

    public static int Saldo => D.saldo;
    public static bool Tiene(int skin) => skin <= 0 || D.skins.Contains(skin);

    public static int Recompensa(int metros)
    {
        if (metros <= 0) return 0;
        double r = Factor * Math.Pow(metros / 1000.0, Exponente);
        return (int)Math.Min(Math.Floor(r), TopePorPartida);
    }

    public static void Sumar(int cantidad)
    {
        if (cantidad <= 0) return;
        D.saldo = (int)Math.Min((long)D.saldo + cantidad, int.MaxValue);
        Cambiar();
    }

    // Compra la skin si alcanza. Devuelve true si la compro (o ya la tenia).
    // Con el servidor activo la cobra el servidor (el precio sale de su tabla, no de aca).
    public static async System.Threading.Tasks.Task<bool> Comprar(int skin, int precio)
    {
        if (Tiene(skin)) return true;
        if (CuentaJugador.EsInvitado) return false; // los invitados no pueden comprar: tienen que iniciar sesion
        if (precio < 0 || D.saldo < precio) return false;
        var r = await Servidor.Comprar(skin);
        if (r != null) return r.ok && Tiene(skin);
        if (Servidor.Activo || D.saldo < precio || Tiene(skin)) return Tiene(skin);
        D.saldo -= precio;
        D.skins.Add(skin);
        Cambiar();
        _ = NubeJugador.Guardar();
        return true;
    }

    // Lo que contesta el servidor manda sobre lo local
    public static void AplicarServidor(int saldo, List<int> skins)
    {
        datos = new Datos { saldo = Math.Max(0, saldo), skins = skins != null ? new List<int>(skins) : new List<int>(), version = D.version + 1 };
        if (!datos.skins.Contains(0)) datos.skins.Add(0);
        try { PlayerPrefs.SetString(ClaveDueno, Unity.Services.Authentication.AuthenticationService.Instance.PlayerId); } catch (Exception) { }
        Escribir();
        if (!Tiene(PlayerSkin.Elegida)) PlayerSkin.Elegida = 0;
        Cambio?.Invoke();
    }

    // ---- Sincronizacion (la usa NubeJugador) ----

    // JSON para subir a la nube, solo si los datos locales son de esa cuenta (null = no subir).
    public static string ParaNube(string playerId)
    {
        string dueno = PlayerPrefs.GetString(ClaveDueno, "");
        if (dueno != "" && dueno != playerId) return null;
        return JsonUtility.ToJson(D);
    }

    // Une lo local con lo de la nube al entrar a una cuenta.
    // - Misma cuenta (o datos locales sin dueno, p. ej. al vincular el invitado): gana la version mas nueva.
    // - Otra cuenta: se toma lo de la nube, o una billetera nueva con el saldo inicial si no tiene nada.
    public static void Sincronizar(string playerId, string jsonNube)
    {
        Datos nube = Parsear(jsonNube);
        string dueno = PlayerPrefs.GetString(ClaveDueno, "");
        bool mismaCuenta = dueno == "" || dueno == playerId;

        if (mismaCuenta) { if (nube != null && nube.version > D.version) datos = nube; }
        else datos = nube ?? new Datos();

        PlayerPrefs.SetString(ClaveDueno, playerId);
        Escribir();
        // La skin equipada tiene que ser una que posea (p. ej. al cerrar sesion y quedar como invitado nuevo)
        if (!Tiene(PlayerSkin.Elegida)) PlayerSkin.Elegida = 0;
        Cambio?.Invoke();
    }

    static void Cambiar()
    {
        D.version++;
        Escribir();
        Cambio?.Invoke();
    }

    static void Escribir()
    {
        PlayerPrefs.SetString(ClaveLocal, JsonUtility.ToJson(D));
        PlayerPrefs.Save();
    }

    static Datos Leer() => Parsear(PlayerPrefs.GetString(ClaveLocal, "")) ?? new Datos();

    static Datos Parsear(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            Datos d = JsonUtility.FromJson<Datos>(json);
            if (d == null) return null;
            if (d.skins == null) d.skins = new List<int>();
            if (!d.skins.Contains(0)) d.skins.Add(0);
            if (d.saldo < 0) d.saldo = 0;
            return d;
        }
        catch (Exception) { return null; }
    }
}
