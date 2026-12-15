using UnityEngine;

// Aplica la skin elegida en el menú (PlayerPrefs "PlayerSkin") al Player al empezar la partida.
// Todas las skins son de Mixamo (mismo esqueleto mixamorig), así que usan el mismo Animator y animaciones.
// Skin 0 = el modelo que ya está en la escena. Para las demás se cambia el modelo, el avatar
// y, si tienen, los sonidos de muerte y salto (si no, se reusan los del soldado).
public class PlayerSkin : MonoBehaviour
{
    public const string PrefKey = "PlayerSkin";

    [System.Serializable]
    public class Skin
    {
        public string nombre;
        public GameObject modelo;      // FBX del personaje. Vacío = modelo actual de la escena
        public Avatar avatar;          // avatar humanoide de ese FBX
        public AudioClip[] sonidosMuerte; // una al azar por partida; vacío = se usa el actual
        public AudioClip[] sonidosSalto; // vacío = se usan los actuales
    }

    public Skin[] skins;

    public static int Elegida
    {
        get => PlayerPrefs.GetInt(PrefKey, 0);
        set { PlayerPrefs.SetInt(PrefKey, value); PlayerPrefs.Save(); }
    }

    void Awake()
    {
        if (skins == null || skins.Length == 0) return;
        int i = Mathf.Clamp(Elegida, 0, skins.Length - 1);
        Skin s = skins[i];

        if (s.modelo != null) CambiarModelo(s);

        MovementControlls mc = GetComponent<MovementControlls>();
        if (mc != null)
        {
            if (s.sonidosMuerte != null && s.sonidosMuerte.Length > 0 && mc.deathSound != null)
            {
                AudioClip m = s.sonidosMuerte[Random.Range(0, s.sonidosMuerte.Length)];
                if (m != null) { mc.deathSound.clip = m; m.LoadAudioData(); } // cargada desde ya, para que suene justo al morir
            }
            if (s.sonidosSalto != null && s.sonidosSalto.Length > 0)
            {
                mc.jumpClips = s.sonidosSalto;
                foreach (AudioClip c in s.sonidosSalto) if (c != null) c.LoadAudioData();
            }
        }
    }

    void CambiarModelo(Skin s)
    {
        // Saca las mallas y el esqueleto del modelo actual (el Animator y los scripts quedan en el root)
        for (int c = transform.childCount - 1; c >= 0; c--)
        {
            Transform hijo = transform.GetChild(c);
            if (hijo.GetComponent<SkinnedMeshRenderer>() != null || hijo.name.StartsWith("mixamorig"))
                DestroyImmediate(hijo.gameObject);
        }

        // Pasa las mallas y el esqueleto del modelo nuevo al Player
        GameObject nuevo = Instantiate(s.modelo);
        Transform raiz = nuevo.transform;
        while (raiz.childCount > 0)
        {
            Transform hijo = raiz.GetChild(0);
            hijo.SetParent(transform, false);
        }
        Destroy(nuevo);

        Animator anim = GetComponent<Animator>();
        if (anim != null)
        {
            if (s.avatar != null) anim.avatar = s.avatar;
            anim.Rebind();
        }
    }
}
