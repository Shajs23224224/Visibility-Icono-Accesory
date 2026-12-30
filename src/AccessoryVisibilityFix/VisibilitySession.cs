using System;
using System.Numerics;

namespace AccessoryVisibilityFix
{
    /// <summary>
    /// Estado de visibilidad de un jugador conectado. Sin dependencias de Terraria/TShock.
    /// Bit i de la máscara = Player.hideVisibleAccessory[i] (true = oculto).
    /// </summary>
    public sealed class VisibilitySession
    {
        public const int LoadoutCount = 3;
        public const ushort FullMask = 0x3FF;

        private readonly ushort?[] _masks = new ushort?[LoadoutCount];
        private readonly Action<int, ushort> _persist;

        // Máscara que el cliente tenía antes del último envío nuestro, que puede seguir en vuelo
        // (incluso si era igual: pisaría un clic hecho antes de recibirlo). null = nada pendiente.
        private ushort? _clientBefore;

        public VisibilitySession(ushort?[] loaded, Action<int, ushort> persist)
        {
            Array.Copy(loaded, _masks, LoadoutCount);
            _persist = persist;
        }

        public ushort? Get(int loadout) => _masks[loadout];

        /// <summary>El jugador ya está en el mundo: máscara que debe quedar en el loadout activo.</summary>
        public ushort Activate(int loadout, ushort serverMask)
        {
            serverMask &= FullMask;
            if (_masks[loadout] == null) Store(loadout, serverMask);
            ushort target = _masks[loadout].Value;
            _clientBefore = serverMask;
            return target;
        }

        /// <summary>
        /// El cliente cambió de loadout (paquete 147).
        /// Devuelve la máscara a imponer, o null para no tocar el paquete.
        /// </summary>
        public ushort? Switch(int loadout, ushort clientMask, ushort serverMask, bool serverOnSameLoadout, bool playing)
        {
            clientMask &= FullMask;

            if (!playing)
            {
                // Durante el handshake el estado del cliente no es fiable: nunca se guarda.
                _clientBefore = null;
                return _masks[loadout] ?? (serverOnSameLoadout ? (ushort?)(serverMask & FullMask) : null);
            }

            if (_masks[loadout] == null) Store(loadout, clientMask);
            ushort target = _masks[loadout].Value;
            _clientBefore = clientMask;
            return target;
        }

        /// <summary>
        /// El servidor aceptó un PlayerInfo del cliente. Un clic en el ojo cambia un solo bit.
        /// Devuelve la máscara que hay que reenviar al cliente si había una corrección en vuelo.
        /// </summary>
        public ushort? ClientChanged(int loadout, ushort observed)
        {
            observed &= FullMask;

            if (_clientBefore is ushort before && _masks[loadout] is ushort target && observed != target)
            {
                // A más de un bit de lo corregido: el cliente aún no había aplicado la corrección,
                // así que se conserva solo lo que cambió respecto a lo que veía.
                bool stale = BitOperations.PopCount((uint)(observed ^ target)) > 1;
                ushort result = stale ? (ushort)((target ^ (observed ^ before)) & FullMask) : observed;
                _clientBefore = stale ? observed : (ushort?)null;
                Store(loadout, result);
                return result; // reenviar siempre: el cliente termina mostrando lo guardado
            }

            _clientBefore = null;
            Store(loadout, observed);
            return null;
        }

        private void Store(int loadout, ushort mask)
        {
            if (_masks[loadout] == mask) return;
            _masks[loadout] = mask;
            _persist(loadout, mask);
        }
    }
}
