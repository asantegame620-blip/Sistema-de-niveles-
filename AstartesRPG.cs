using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Terraria;
using TerrariaApi.Server;
using TShockAPI;

namespace AstartesRPG
{
    [ApiVersion(2, 1)]
    public class AstartesPlugin : TerrariaPlugin
    {
        public override string Name => "AstartesRPG";
        public override string Author => "Servidor";
        public override string Description => "Sistema de 8 rangos Adeptus Astartes en español";
        public override Version Version => new Version(1, 0, 0);

        private Dictionary<string, int> PuntosJugador = new Dictionary<string, int>();
        private string RutaGuardado => Path.Combine(TShock.SavePath, "AstartesPuntos.json");

        private readonly (string Nombre, string Grupo, int Costo)[] Rangos = new[]
        {
            ("Neófito", "neofito", 0),
            ("Hermano de Batalla", "hermano_batalla", 1000),
            ("Sargento", "sargento", 5000),
            ("Sargento Veterano", "sargento_veterano", 15000),
            ("Teniente", "teniente", 40000),
            ("Capitán", "capitan", 100000),
            ("Guardia de Honor", "guardia_honor", 250000),
            ("Señor del Capítulo", "senor_capitulo", 500000)
        };

        public AstartesPlugin(Main game) : base(game) { }

        public override void Initialize()
        {
            CargarDatos();
            ServerApi.Hooks.NpcKilled.Register(this, AlMatarEnemigo);
            Commands.ChatCommands.Add(new Command("astartes.usar", CmdRango, "rango", "nivel"));
            Commands.ChatCommands.Add(new Command("astartes.usar", CmdAscender, "ascender", "rankup"));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ServerApi.Hooks.NpcKilled.Deregister(this, AlMatarEnemigo);
                GuardarDatos();
            }
            base.Dispose(disposing);
        }

        private void AlMatarEnemigo(NpcKilledEventArgs args)
        {
            if (args.npc == null || args.npc.friendly || args.npc.SpawnedFromStatue) return;

            int idJugador = args.npc.lastInteraction;
            if (idJugador < 0 || idJugador >= Main.maxPlayers) return;

            TSPlayer jugador = TShock.Players[idJugador];
            if (jugador == null || !jugador.IsLoggedIn) return;

            int ganancia = args.npc.boss ? 500 : 15;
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

            int indiceActual = -1;
            for (int i = 0; i < Rangos.Length; i++)
            {
                if (Rangos[i].Grupo.Equals(grupoActual, StringComparison.OrdinalIgnoreCase))
                {
                    indiceActual = i;
                    break;
                }
            }

            if (indiceActual == -1)
            {
                TShock.UserAccounts.SetUserGroup(args.Player.Account, Rangos[0].Grupo);
                args.Player.SendSuccessMessage($"¡Has sido reclutado como {Rangos[0].Nombre}!");
                return;
            }

            if (indiceActual >= Rangos.Length - 1)
            {
                args.Player.SendWarningMessage("Ya alcanzaste el rango máximo: Señor del Capítulo.");
                return;
            }

            var siguiente = Rangos[indiceActual + 1];
            if (puntos < siguiente.Costo)
            {
                args.Player.SendErrorMessage($"Necesitas {siguiente.Costo} puntos para ascender a {siguiente.Nombre}. Tienes: {puntos}.");
                return;
            }

            PuntosJugador[cuenta] -= siguiente.Costo;
            TShock.UserAccounts.SetUserGroup(args.Player.Account, siguiente.Grupo);
            GuardarDatos();

            TSPlayer.All.SendSuccessMessage($"¡Por el Emperador! {args.Player.Name} ha ascendido a {siguiente.Nombre}.");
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
