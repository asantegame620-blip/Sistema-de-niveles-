using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Terraria;
using TerrariaApi.Server;
using TShockAPI;
using TShockAPI.Hooks;

namespace AstartesRPG
{
    public class RangoInfo
    {
        public string Nombre { get; set; }
        public string Grupo { get; set; }
        public int Costo { get; set; }
        public List<string> ItemsRecompensa { get; set; } = new List<string>();
        public List<string> ComandosAlAscender { get; set; } = new List<string>();
    }

    public class ConfigAstartes
    {
        public int PuntosPorEnemigo { get; set; } = 15;
        public int PuntosPorJefe { get; set; } = 500;
        public List<RangoInfo> Rangos { get; set; } = new List<RangoInfo>
        {
            new RangoInfo { 
                Nombre = "Neófito", Grupo = "neofito", Costo = 0,
                ItemsRecompensa = new List<string> { "8:1550" },
                ComandosAlAscender = new List<string>()
            },
            new RangoInfo { 
                Nombre = "Hermano de Batalla", Grupo = "hermano_batalla", Costo = 20000,
                ItemsRecompensa = new List<string> { "29:1", "109:1" },
                ComandosAlAscender = new List<string>()
            },
            new RangoInfo { 
                Nombre = "Sargento", Grupo = "sargento", Costo = 100000,
                ItemsRecompensa = new List<string>(),
                ComandosAlAscender = new List<string>()
            },
            new RangoInfo { 
                Nombre = "Sargento Veterano", Grupo = "sargento_veterano", Costo = 250000,
                ItemsRecompensa = new List<string>(),
                ComandosAlAscender = new List<string>()
            },
            new RangoInfo { 
                Nombre = "Teniente", Grupo = "teniente", Costo = 500000,
                ItemsRecompensa = new List<string>(),
                ComandosAlAscender = new List<string>()
            },
            new RangoInfo { 
                Nombre = "Capitán", Grupo = "capitan", Costo = 1000000,
                ItemsRecompensa = new List<string>(),
                ComandosAlAscender = new List<string>()
            },
            new RangoInfo { 
                Nombre = "Guardia de Honor", Grupo = "guardia_honor", Costo = 2500000,
                ItemsRecompensa = new List<string>(),
                ComandosAlAscender = new List<string>()
            },
            new RangoInfo { 
                Nombre = "Señor del Capítulo", Grupo = "senor_capitulo", Costo = 5000000,
                ItemsRecompensa = new List<string> { "4956:1" },
                ComandosAlAscender = new List<string>()
            }
        };
    }

    [ApiVersion(2, 1)]
    public class AstartesPlugin : TerrariaPlugin
    {
        public override string Name => "AstartesRPG";
        public override string Author => "Servidor";
        public override string Description => "Sistema de 8 rangos Adeptus Astartes con recompensas";
        public override Version Version => new Version(1, 3, 0);

        private Dictionary<string, int> PuntosJugador = new Dictionary<string, int>();
        private ConfigAstartes Config = new ConfigAstartes();

        private string RutaGuardado => Path.Combine(TShock.SavePath, "AstartesPuntos.json");
        private string RutaConfig => Path.Combine(TShock.SavePath, "AstartesConfig.json");

        public AstartesPlugin(Main game) : base(game) { }

        public override void Initialize()
        {
            CargarConfig();
            CargarDatos();
            ServerApi.Hooks.NpcKilled.Register(this, AlMatarEnemigo);
            GeneralHooks.ReloadEvent += AlRecargar;
            Commands.ChatCommands.Add(new Command("astartes.usar", CmdRango, "rango", "nivel"));
            Commands.ChatCommands.Add(new Command("astartes.usar", CmdAscender, "ascender", "rankup"));
            Commands.ChatCommands.Add(new Command("astartes.admin", CmdDarPuntos, "darpuntos"));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ServerApi.Hooks.NpcKilled.Deregister(this, AlMatarEnemigo);
                GeneralHooks.ReloadEvent -= AlRecargar;
                GuardarDatos();
            }
            base.Dispose(disposing);
        }

        private void AlRecargar(ReloadEventArgs e)
        {
            CargarConfig();
            e.Player.SendSuccessMessage("[Astartes] Configuración y recompensas recargadas.");
        }

        private void AlMatarEnemigo(NpcKilledEventArgs args)
        {
            if (args.npc == null || args.npc.friendly || args.npc.SpawnedFromStatue) return;

            int idJugador = args.npc.lastInteraction;
            if (idJugador < 0 || idJugador >= Main.maxPlayers) return;

            TSPlayer jugador = TShock.Players[idJugador];
            if (jugador == null || !jugador.IsLoggedIn) return;

            int ganancia = args.npc.boss ? Config.PuntosPorJefe : Config.PuntosPorEnemigo;
            string cuenta = jugador.Account.Name;

            if (!PuntosJugador.ContainsKey(cuenta))
                PuntosJugador[cuenta] = 0;

            PuntosJugador[cuenta] += ganancia;

            if (args.npc.boss)
            {
                jugador.SendSuccessMessage($"[Astartes] ¡Jefe derrotado! Ganaste {ganancia} puntos de honor. Total: {PuntosJugador[cuenta]}");
                GuardarDatos();
            }
        }

        private void CmdRango(CommandArgs args)
        {
            if (!args.Player.IsLoggedIn)
            {
                args.Player.SendErrorMessage("Debes iniciar sesión para ver tu rango.");
                return;
            }

            string cuenta = args.Player.Account.Name;
            int puntos = PuntosJugador.ContainsKey(cuenta) ? PuntosJugador[cuenta] : 0;
            string grupoActual = args.Player.Group.Name;

            args.Player.SendInfoMessage("=== Estado Adeptus Astartes ===");
            args.Player.SendInfoMessage($"Rango actual: {grupoActual} | Puntos de Honor: {puntos}");
            args.Player.SendInfoMessage("Usa /ascender para subir al siguiente escalafón.");
        }

        private void CmdAscender(CommandArgs args)
        {
            if (!args.Player.IsLoggedIn)
            {
                args.Player.SendErrorMessage("Debes iniciar sesión para ascender.");
                return;
            }

            string cuenta = args.Player.Account.Name;
            int puntos = PuntosJugador.ContainsKey(cuenta) ? PuntosJugador[cuenta] : 0;
            string grupoActual = args.Player.Group.Name;

            int indiceActual = Config.Rangos.FindIndex(r => r.Grupo.Equals(grupoActual, StringComparison.OrdinalIgnoreCase));

            if (indiceActual == -1 && Config.Rangos.Count > 0)
            {
                var inicial = Config.Rangos[0];
                TShock.UserAccounts.SetUserGroup(args.Player.Account, inicial.Grupo);
                EntregarRecompensas(args.Player, inicial);
                args.Player.SendSuccessMessage($"¡Has sido reclutado como {inicial.Nombre}!");
                return;
            }

            if (indiceActual >= Config.Rangos.Count - 1)
            {
                args.Player.SendWarningMessage($"Ya alcanzaste el rango máximo: {Config.Rangos[indiceActual].Nombre}.");
                return;
            }

            var siguiente = Config.Rangos[indiceActual + 1];
            if (puntos < siguiente.Costo)
            {
                args.Player.SendErrorMessage($"Necesitas {siguiente.Costo} puntos para ascender a {siguiente.Nombre}. Tienes: {puntos}.");
                return;
            }

            PuntosJugador[cuenta] -= siguiente.Costo;
            TShock.UserAccounts.SetUserGroup(args.Player.Account, siguiente.Grupo);
            EntregarRecompensas(args.Player, siguiente);
            GuardarDatos();

            TSPlayer.All.SendSuccessMessage($"¡Por el Emperador! {args.Player.Name} ha ascendido a {siguiente.Nombre}.");
        }

        private void CmdDarPuntos(CommandArgs args)
        {
            if (args.Parameters.Count < 2 || !int.TryParse(args.Parameters[1], out int cantidad))
            {
                args.Player.SendErrorMessage("Uso: /darpuntos <nombreCuenta> <cantidad>");
                return;
            }

            string cuenta = args.Parameters[0];
            if (!PuntosJugador.ContainsKey(cuenta))
                PuntosJugador[cuenta] = 0;

            PuntosJugador[cuenta] += cantidad;
            GuardarDatos();
            args.Player.SendSuccessMessage($"[Astartes] Se agregaron {cantidad} puntos a {cuenta}. Total: {PuntosJugador[cuenta]}");
        }

        private void EntregarRecompensas(TSPlayer jugador, RangoInfo rango)
        {
            if (rango.ItemsRecompensa != null)
            {
                foreach (string entry in rango.ItemsRecompensa)
                {
                    if (string.IsNullOrWhiteSpace(entry)) continue;

                    string[] partes = entry.Split(':');
                    if (int.TryParse(partes[0], out int itemId))
                    {
                        int cantidad = 1;
                        if (partes.Length > 1 && int.TryParse(partes[1], out int cantParsed))
                        {
                            cantidad = Math.Max(1, cantParsed);
                        }

                        Item item = TShock.Utils.GetItemById(itemId);
                        if (item != null)
                        {
                            jugador.GiveItem(item.type, cantidad);
                        }
                    }
                }
            }

            if (rango.ComandosAlAscender != null)
            {
                foreach (string cmd in rango.ComandosAlAscender)
                {
                    string comandoFinal = cmd.Replace("{jugador}", $"\"{jugador.Name}\"");
                    Commands.HandleCommand(TSPlayer.Server, comandoFinal);
                    }
}
}
private void CargarConfig()
{
if (!File.Exists(RutaConfig))
{
string jsonNuevo = JsonSerializer.Serialize(Config, new JsonSerializerOptions { WriteIndented = true });
File.WriteAllText(RutaConfig, jsonNuevo);
return;
}
string json = File.ReadAllText(RutaConfig);
Config = JsonSerializer.Deserialize        private void CargarConfig()
        {
            if (!File.Exists(RutaConfig))
            {
                string jsonNuevo = JsonSerializer.Serialize(Config, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(RutaConfig, jsonNuevo);
                return;
            }
            string json = File.ReadAllText(RutaConfig);
            Config = JsonSerializer.Deserialize<ConfigAstartes>(json) ?? new ConfigAstartes();
        }

        private void CargarDatos()
        {
            if (File.Exists(RutaGuardado))
            {
                string json = File.ReadAllText(RutaGuardado);
                PuntosJugador = JsonSerializer.Deserialize<Dictionary<string, int>>(json) ?? new Dictionary<string, int>();
            }
        }

        private void GuardarDatos()
        {
            string json = JsonSerializer.Serialize(PuntosJugador, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(RutaGuardado, json);
        }
    }
}
(json) ?? new ConfigAstartes();
}
private void CargarDatos()
{
if (File.Exists(RutaGuardado))
{
string json = File.ReadAllText(RutaGuardado);
PuntosJugador = JsonSerializer.Deserialize<Dictionary<string, int>>(json) ?? new Dictionary<string, int>();
}
}
private void GuardarDatos()
{
string json = JsonSerializer.Serialize(PuntosJugador, new JsonSerializerOptions { WriteIndented = true });
File.WriteAllText(RutaGuardado, json);
}
}
}
