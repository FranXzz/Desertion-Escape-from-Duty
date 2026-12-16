// Cloud Code (Unity Gaming Services) - script "Partida".
// Lo que importa para las trampas pasa aca, en el servidor, y no en el navegador del jugador:
//  - el puntaje del leaderboard solo lo escribe este script, despues de validar la partida;
//  - las dog tags se calculan y se suman aca, y la billetera (saldo + skins) vive en Cloud Save
//    "protected", que el jugador puede leer pero no escribir.
//
// Acciones (parametro "accion"):
//  iniciar   -> guarda la hora de inicio de la partida (hora del servidor) y devuelve su id
//  terminar  -> valida los metros contra el tiempo real que paso, suma dog tags, guarda el record
//               y, si "publicar" es true y es record, lo sube al leaderboard
//  publicar  -> sube al leaderboard el record ya validado (invitado que eligio nick despues)
//  billetera -> devuelve saldo y skins (la primera vez migra la billetera vieja del cliente)
//  comprar   -> compra la skin "skin" con el precio de la tabla de aca
//
// Se publica en el Dashboard: Cloud Code > Scripts > Create script, nombre "Partida", JavaScript.

const { DataApi } = require("@unity-services/cloud-save-1.4");
const { LeaderboardsApi } = require("@unity-services/leaderboards-1.1");

const LEADERBOARD = "Leaderboard";

// Dog tags: mismas cuentas que DogTags.cs
const SALDO_INICIAL = 10000;
const FACTOR = 34;
const EXPONENTE = 1.3;
const TOPE_POR_PARTIDA = 3000;
const PRECIOS = { 1: 10000, 2: 10000 }; // indice de skin -> precio (la 0 es gratis). Igual que MenuCustomization.precios

// Validacion: la distancia fisica maxima posible en T segundos, con margen de sobra.
// El juego arranca a 7 m/s (+ ~4.4 de la animacion), acelera 0.3 m/s2 y topa en 80 (+ la animacion).
const V0 = 12;          // m/s al arrancar (con margen)
const ACELERACION = 0.3;
const VMAX = 86;        // m/s tope (con margen)
const MULTIPLICADOR = 2.5; // latas x2/x4: el contador nunca llega a 2.5 veces la distancia real
const MARGEN_METROS = 3000;
const MAX_SEGUNDOS = 3 * 3600; // una partida no puede durar mas que esto

function recompensa(metros) {
  if (metros <= 0) return 0;
  return Math.min(Math.floor(FACTOR * Math.pow(metros / 1000, EXPONENTE)), TOPE_POR_PARTIDA);
}

function distanciaMaxima(t) {
  const t1 = (VMAX - V0) / ACELERACION;
  if (t <= t1) return V0 * t + ACELERACION * t * t / 2;
  return V0 * t1 + ACELERACION * t1 * t1 / 2 + VMAX * (t - t1);
}

module.exports = async ({ params, context, logger }) => {
  const { projectId, playerId } = context;
  const save = new DataApi(context);

  const leer = async (clave) => {
    const r = await save.getProtectedItems(projectId, playerId, [clave]);
    const item = (r.data.results || []).find((x) => x.key === clave);
    return item ? item.value : null;
  };
  const escribir = (clave, valor) => save.setProtectedItem(projectId, playerId, { key: clave, value: valor });

  const billetera = async () => {
    let b = await leer("billetera");
    if (b) return b;
    // Migracion: antes la billetera la guardaba el cliente en Cloud Save comun (un JSON en "billetera")
    b = { saldo: SALDO_INICIAL, skins: [0] };
    try {
      const r = await save.getItems(projectId, playerId, ["billetera"]);
      const item = (r.data.results || []).find((x) => x.key === "billetera");
      if (item) {
        const v = typeof item.value === "string" ? JSON.parse(item.value) : item.value;
        if (v && Number.isFinite(v.saldo)) b.saldo = Math.max(0, Math.floor(v.saldo));
        if (v && Array.isArray(v.skins)) b.skins = v.skins.filter((s) => Number.isInteger(s) && PRECIOS[s] !== undefined);
      }
    } catch (e) {
      logger.warning("No se pudo leer la billetera vieja", { "error.message": e.message });
    }
    if (!b.skins.includes(0)) b.skins.unshift(0);
    await escribir("billetera", b);
    return b;
  };

  const publicarEnLeaderboard = async (metros) => {
    const metadata = { t: String(Math.floor(Date.now() / 1000)) };
    if (params.cuenta === true) metadata.cuenta = "1";
    if (typeof params.pais === "string" && /^[A-Z]{2}$/.test(params.pais)) metadata.pais = params.pais;
    const lb = new LeaderboardsApi(context); // como servidor: el jugador no puede escribir directo
    await lb.addLeaderboardPlayerScore(projectId, LEADERBOARD, playerId, { score: metros, metadata });
  };

  const respuesta = (b, extra) => Object.assign({ ok: true, saldo: b.saldo, skins: b.skins }, extra);

  switch (params.accion) {
    case "iniciar": {
      const id = Math.random().toString(36).slice(2) + Date.now().toString(36);
      await escribir("partida", { id, inicio: Date.now() });
      return { ok: true, id };
    }

    case "terminar": {
      const partida = await leer("partida");
      const b = await billetera();
      if (!partida || !partida.id || partida.id !== params.id) return respuesta(b, { ok: false, motivo: "sin partida" });
      await escribir("partida", { id: null, inicio: 0 }); // cada partida se cobra una sola vez

      const metros = Math.floor(Number(params.metros));
      if (!Number.isFinite(metros) || metros < 0) return respuesta(b, { ok: false, motivo: "metros invalidos" });
      const segundos = Math.min((Date.now() - partida.inicio) / 1000, MAX_SEGUNDOS);
      const limite = distanciaMaxima(segundos) * MULTIPLICADOR + MARGEN_METROS;
      if (metros > limite) {
        logger.warning("Puntaje imposible rechazado", { playerId, metros, segundos: Math.round(segundos), limite: Math.round(limite) });
        return respuesta(b, { ok: false, motivo: "puntaje imposible" });
      }

      const dogTags = recompensa(metros);
      b.saldo = Math.min(b.saldo + dogTags, 2147483647);
      await escribir("billetera", b);

      const record = Number(await leer("record")) || 0;
      const nuevo = metros > record;
      if (nuevo) await escribir("record", metros);
      if (nuevo && params.publicar === true) await publicarEnLeaderboard(metros);
      return respuesta(b, { dogTags, record: Math.max(record, metros) });
    }

    case "publicar": {
      const record = Number(await leer("record")) || 0;
      if (record > 0) await publicarEnLeaderboard(record);
      return { ok: record > 0, record };
    }

    case "billetera":
      return respuesta(await billetera());

    case "comprar": {
      const b = await billetera();
      const skin = Math.floor(Number(params.skin));
      const precio = PRECIOS[skin];
      if (precio === undefined) return respuesta(b, { ok: false, motivo: "skin invalida" });
      if (b.skins.includes(skin)) return respuesta(b);
      if (b.saldo < precio) return respuesta(b, { ok: false, motivo: "saldo insuficiente" });
      b.saldo -= precio;
      b.skins.push(skin);
      await escribir("billetera", b);
      return respuesta(b);
    }

    default:
      return { ok: false, motivo: "accion desconocida" };
  }
};

module.exports.params = {
  accion: { type: "String", required: true },
  id: { type: "String", required: false },
  metros: { type: "Numeric", required: false },
  publicar: { type: "Boolean", required: false },
  pais: { type: "String", required: false },
  cuenta: { type: "Boolean", required: false },
  skin: { type: "Numeric", required: false },
};
