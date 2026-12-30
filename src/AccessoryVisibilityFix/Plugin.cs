using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.ID;
using TerrariaApi.Server;
using TShockAPI;
using TShockAPI.Hooks;

namespace AccessoryVisibilityFix
{
    [ApiVersion(2, 1)]
    public sealed class Plugin : TerrariaPlugin
    {
        public override string Name => "AccessoryVisibilityFix";
        public override string Author => "J";
        public override string Description => "Persiste la visibilidad de accesorios de los tres loadouts (SSC).";
        public override Version Version => new Version(1, 0, 0);

        private readonly object _gate = new object();
        private readonly VisibilitySession[] _sessions = new VisibilitySession[Main.maxPlayers];
        private readonly bool[] _playing = new bool[Main.maxPlayers];

        // Índice + 1 del cliente cuyo PlayerInfo se está procesando en este hilo (0 = ninguno).
        [ThreadStatic] private static int _infoSender;

        private PluginConfig _config;
        private VisibilityStore _store;
        private Command _command;

        public Plugin(Main game) : base(game)
        {
            Order = 10; // después de TShock
        }

        public override void Initialize()
        {
            Directory.CreateDirectory(TShock.SavePath);
            _config = PluginConfig.LoadOrCreate(Path.Combine(TShock.SavePath, "AccessoryVisibilityFix.json"));
            _store = new VisibilityStore(Path.Combine(TShock.SavePath, _config.DatabaseFile));

            ServerApi.Hooks.NetGetData.Register(this, OnGetDataFirst, int.MaxValue);
            ServerApi.Hooks.NetGetData.Register(this, OnGetDataLast, int.MinValue);
            ServerApi.Hooks.NetSendData.Register(this, OnSendData, int.MinValue);
            ServerApi.Hooks.NetGreetPlayer.Register(this, OnGreet, int.MinValue);
            ServerApi.Hooks.ServerLeave.Register(this, OnLeave);
            PlayerHooks.PlayerPostLogin += OnPostLogin;

            _command = new Command(OnCommand, "avf") { HelpText = "Muestra tu visibilidad guardada por loadout." };
            Commands.ChatCommands.Add(_command);

            TShock.Log.ConsoleInfo("[AVF] Cargado.");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ServerApi.Hooks.NetGetData.Deregister(this, OnGetDataFirst);
                ServerApi.Hooks.NetGetData.Deregister(this, OnGetDataLast);
                ServerApi.Hooks.NetSendData.Deregister(this, OnSendData);
                ServerApi.Hooks.NetGreetPlayer.Deregister(this, OnGreet);
                ServerApi.Hooks.ServerLeave.Deregister(this, OnLeave);
                PlayerHooks.PlayerPostLogin -= OnPostLogin;
                Commands.ChatCommands.Remove(_command);
                lock (_gate)
                {
                    _store?.Dispose();
                    _store = null;
                }
            }
            base.Dispose(disposing);
        }

        // ---------- Hooks ----------

        private void OnGetDataFirst(GetDataEventArgs e)
        {
            // Si el PlayerInfo anterior no se reenvió, ya terminó de procesarse: se lee ahora.
            // Así la captura no depende del reenvío ni del orden de los hooks.
            int pending = _infoSender - 1;
            _infoSender = 0; // antes de capturar, para no reentrar desde nuestros propios envíos
            if (pending >= 0) CaptureInfo(pending);
            _infoSender = e.MsgID == PacketTypes.PlayerInfo ? e.Msg.whoAmI + 1 : 0;
        }

        /// <summary>Cambio de loadout. Formato: [jugador u8][loadout u8][máscara u16 LE].</summary>
        private void OnGetDataLast(GetDataEventArgs e)
        {
            if (e.MsgID != PacketTypes.SyncLoadout) return;

            int who = e.Msg.whoAmI;
            byte[] data = e.Msg.readBuffer;
            int at = e.Index;
            if (e.Length < 4 || at < 0 || at + 4 > data.Length) return;

            int loadout = data[at + 1];
            if (loadout >= VisibilitySession.LoadoutCount) return;

            lock (_gate)
            {
                if (!TryGet(who, out var session, out var player)) return;
                if (e.Handled)
                {
                    Debug(player, "cambio de loadout rechazado por TShock u otro plugin");
                    return;
                }

                Player tplayer = player.TPlayer;
                ushort clientMask = (ushort)(data[at + 2] | (data[at + 3] << 8));
                ushort? forced = session.Switch(loadout, clientMask, Read(tplayer),
                    tplayer.CurrentLoadoutIndex == loadout, _playing[who]);
                if (!forced.HasValue) return;

                ushort mask = forced.Value;

                // Lo mismo que hará Terraria al procesar el paquete, adelantado para poder
                // enviar la corrección. Su llamada posterior no hace nada (mismo índice).
                tplayer.TrySwitchingLoadout(loadout);
                Write(tplayer, mask);
                data[at + 2] = (byte)mask;
                data[at + 3] = (byte)(mask >> 8);

                // PlayerInfo y no 147: nunca hace que el cliente cambie de loadout, así que no hay bucles.
                if (_playing[who]) SendInfo(who, who, -1);
                Debug(player, $"loadout {loadout + 1}: cliente={clientMask} aplicado={mask}");
            }
        }

        /// <summary>El reenvío a los demás indica que el servidor ya aceptó el PlayerInfo del cliente.</summary>
        private void OnSendData(SendDataEventArgs e)
        {
            int who = _infoSender - 1;
            if (who < 0 || e.MsgId != PacketTypes.PlayerInfo || e.remoteClient != -1
                || e.ignoreClient != who || e.number != who) return;
            _infoSender = 0;
            CaptureInfo(who);
        }

        private void CaptureInfo(int who)
        {
            lock (_gate)
            {
                if (who < 0 || who >= _playing.Length || !_playing[who]) return;
                if (!TryGet(who, out var session, out var player)) return;

                Player tplayer = player.TPlayer;
                ushort? resend = session.ClientChanged(tplayer.CurrentLoadoutIndex, Read(tplayer));
                if (resend.HasValue)
                {
                    Write(tplayer, resend.Value);
                    SendInfo(who, who, -1);
                    SendInfo(who, -1, who);
                }
                Debug(player, $"loadout {tplayer.CurrentLoadoutIndex + 1}: guardado={session.Get(tplayer.CurrentLoadoutIndex)}");
            }
        }

        private void OnGreet(GreetPlayerEventArgs e)
        {
            if (e.Who < 0 || e.Who >= _playing.Length) return;
            lock (_gate)
            {
                _playing[e.Who] = true;
                ApplyActive(e.Who);
            }
        }

        /// <summary>UUID/contraseña al conectar: ocurre antes del greet. /login en juego: después.</summary>
        private void OnPostLogin(PlayerPostLoginEventArgs e)
        {
            int who = e.Player.Index;
            if (who < 0 || who >= _sessions.Length) return;
            lock (_gate)
            {
                _sessions[who] = null; // la cuenta puede haber cambiado: recargar
                if (_playing[who]) ApplyActive(who);
            }
        }

        private void OnLeave(LeaveEventArgs e)
        {
            if (e.Who < 0 || e.Who >= _sessions.Length) return;
            lock (_gate)
            {
                _sessions[e.Who] = null; // cada cambio ya está en disco
                _playing[e.Who] = false;
            }
        }

        // ---------- Internos ----------

        private void ApplyActive(int who)
        {
            if (!TryGet(who, out var session, out var player)) return;

            Player tplayer = player.TPlayer;
            ushort mask = session.Activate(tplayer.CurrentLoadoutIndex, Read(tplayer));
            Write(tplayer, mask);

            _infoSender = 0;
            SendInfo(who, who, -1);  // al propio jugador
            SendInfo(who, -1, who);  // a los demás
            Debug(player, $"restaurado loadout {tplayer.CurrentLoadoutIndex + 1}={mask}");
        }

        private bool TryGet(int who, out VisibilitySession session, out TSPlayer player)
        {
            session = null;
            player = null;
            if (!_config.Enabled || !Main.ServerSideCharacter || _store == null) return false;
            if (who < 0 || who >= _sessions.Length) return false;

            player = TShock.Players[who];
            if (player == null || !player.IsLoggedIn) return false;

            session = _sessions[who] ?? (_sessions[who] = Load(player));
            return session != null;
        }

        private VisibilitySession Load(TSPlayer player)
        {
            string uuid = player.UUID;
            if (string.IsNullOrEmpty(uuid)) return null;
            int account = _config.KeyByAccount ? player.Account.ID : 0;

            try
            {
                return new VisibilitySession(_store.Load(uuid, account), (loadout, mask) =>
                {
                    try { _store?.Save(uuid, account, loadout, mask); }
                    catch (Exception ex) { TShock.Log.ConsoleError($"[AVF] No se pudo guardar: {ex.Message}"); }
                });
            }
            catch (Exception ex)
            {
                // Sin lectura correcta no hay sesión: así nunca se sobrescribe lo guardado.
                TShock.Log.ConsoleError($"[AVF] No se pudo leer: {ex.Message}");
                return null;
            }
        }

        private void OnCommand(CommandArgs args)
        {
            lock (_gate)
            {
                if (!TryGet(args.Player.Index, out var session, out var player))
                {
                    args.Player.SendErrorMessage("[AVF] Requiere SSC activo y sesión iniciada.");
                    return;
                }

                args.Player.SendInfoMessage($"[AVF] Loadout activo: {player.TPlayer.CurrentLoadoutIndex + 1}");
                for (int i = 0; i < VisibilitySession.LoadoutCount; i++)
                    args.Player.SendInfoMessage($"[AVF] Loadout {i + 1}: {Describe(session.Get(i))}");
            }
        }

        private static string Describe(ushort? mask)
        {
            if (!mask.HasValue) return "sin guardar";
            var hidden = new List<int>();
            for (int bit = 3; bit < 10; bit++)
                if ((mask.Value & (1 << bit)) != 0) hidden.Add(bit - 2);
            return hidden.Count == 0 ? "todos visibles" : "accesorios ocultos: " + string.Join(", ", hidden);
        }

        private static ushort Read(Player player)
        {
            bool[] hide = player.hideVisibleAccessory;
            int mask = 0;
            for (int i = 0; i < hide.Length && i < 10; i++)
                if (hide[i]) mask |= 1 << i;
            return (ushort)mask;
        }

        private static void Write(Player player, ushort mask)
        {
            // En el mismo array: PlayerData de SSC mantiene una referencia a él.
            bool[] hide = player.hideVisibleAccessory;
            for (int i = 0; i < hide.Length && i < 10; i++)
                hide[i] = (mask & (1 << i)) != 0;
        }

        private static void SendInfo(int who, int remoteClient, int ignoreClient)
        {
            NetMessage.SendData((int)PacketTypes.PlayerInfo, remoteClient, ignoreClient, null, who);
        }

        private void Debug(TSPlayer player, string message)
        {
            if (_config.DebugLog) TShock.Log.ConsoleInfo($"[AVF] {player.Name}: {message}");
        }
    }
}
