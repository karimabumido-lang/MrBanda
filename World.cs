using Mr_Panda.Game;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Mr_Panda.Network.GamePackets;
using System.Threading;
using System.Threading.Generic;
using Mr_Panda.Network.Sockets;
using Mr_Panda.Game.ConquerStructures;
using Mr_Panda.Game.ConquerStructures.Society;
using Mr_Panda.Client;
using System.Drawing;
using Mr_Panda.Network.GamePackets.EventAlert;
using Mr_Panda.Game.Events;
using Mr_Panda.Database;
using System.Data.SqlClient;
using System.Configuration;
using Mr_Panda.Copra;
using Mr_Panda.Game.Features.Tournaments;
using Mr_Panda.Interfaces;
using Mr_Panda.MaTrix;
using COServer;

namespace Mr_Panda
{
    public class World
    {
        /// <summary>
        /// </summary>
        /// 
        public static TimerRule<Poker.Structures.PokerTable> PokerTables;
        public const int PoleGuard = 3;
        public static ProjectX_V3_Lib.ScriptEngine.ScriptEngine ScriptEngine;
        public static long Carnaval = 0;
        #region Cyclone War
        public static bool cycolne = false;
        public static bool cycolne1 = false;
        public static bool LastTeam = false;
        #endregion Cyclone War
        public static bool Faster = false;
        public static bool Faster1 = false;
        public static bool Faster2 = false;
        public static StaticPool GenericThreadPool;
        public static StaticPool ReceivePool, SendPool;
        public TimerRule<GameState> Buffers, Characters, AutoAttack, Prayer;
        public TimerRule<ClientWrapper> ConnectionReceive, ConnectionReview, ConnectionSend;

        public const uint
            NobilityMapBase = 700,
            ClassPKMapBase = 1730;
        public SteedRace SteedRace;
        public List<KillTournament> Tournaments;
        public CaptureTheFlag CTF;
        private bool ClanWarAI;
        private bool UnionWarAI;
        public bool PureLand;
        public HeroOfGame HeroOfGame = new HeroOfGame();

        public DelayedTask DelayedTask;
        public World()
        {
            GenericThreadPool = new StaticPool(32).Run();
            ReceivePool = new StaticPool(32).Run();
            SendPool = new StaticPool(32).Run();
        }

        public void Init(bool onlylogin = false)
        {
            if (!onlylogin)
            {
                ThunderCloud = new TimerRule<Entity>(ThunderCloudTimer, 250, ThreadPriority.Lowest);
                Buffers = new TimerRule<GameState>(BuffersCallback, 1000, ThreadPriority.BelowNormal);
                Characters = new TimerRule<GameState>(CharactersCallback, 1000, ThreadPriority.BelowNormal);
                AutoAttack = new TimerRule<GameState>(AutoAttackCallback, 1000, ThreadPriority.BelowNormal);
                Prayer = new TimerRule<GameState>(PrayerCallback, 1000, ThreadPriority.BelowNormal);
                PokerTables = new TimerRule<Poker.Structures.PokerTable>(PokerHandler.PokerTablesCallback, 1000, ThreadPriority.Highest);
                Subscribe(WorldTournaments, 1000);
                Subscribe(ServerFunctions, 5000);
                Subscribe(ArenaFunctions, 1000, ThreadPriority.AboveNormal);
            }
            /*ConnectionReview = new TimerRule<ClientWrapper>(connectionReview, 60000, ThreadPriority.Lowest);
            ConnectionReceive = new TimerRule<ClientWrapper>(connectionReceive, 1);
            ConnectionSend = new TimerRule<ClientWrapper>(connectionSend, 1);*/
        }

        public void CreateTournaments()
        {
            DelayedTask = new DelayedTask();
            var map = Kernel.Maps[700];
            ClanWarArena.Create();
            Game.Features.Tournaments.TeamElitePk.TeamTournament.Create();
            Game.Features.Tournaments.TeamElitePk.SkillTeamTournament.Create();
            new Game.StatuesWar();
            //new GuildScoreWar();
            SteedRace = new SteedRace();
            new NobiltyPoleWar();
            new Lobby();
            ElitePKTournament.Create();

            CTF = new CaptureTheFlag();
        }
        /*private void connectionReview(ClientWrapper wrapper, int time)
        {
            ClientWrapper.TryReview(wrapper);
        }
        private void connectionReceive(ClientWrapper wrapper, int time)
        {
            ClientWrapper.TryReceive(wrapper);
        }
        private void connectionSend(ClientWrapper wrapper, int time)
        {
            ClientWrapper.TrySend(wrapper);
        }*/
        public bool tele, tele1, tele2, tele3, tele4, tele5, tele6, tele7 = false;
        public static void TeleEffect(GameState client, ushort X, ushort Y, ushort Map, uint ID)
        {
            Database.DMaps.LoadMap(Map);
            Game.Map map = Kernel.Maps[Map];

            FloorItem floorItem1 = new FloorItem(true);
            floorItem1.ItemID = ID;
            floorItem1.MapID = Map;
            floorItem1.ItemColor = Enums.Color.Black;
            floorItem1.Type = FloorItem.Effect;
            floorItem1.X = X;
            floorItem1.Y = Y;
            floorItem1.OnFloor = Time32.Now;
            floorItem1.Owner = client;
            while (map.Npcs.ContainsKey(floorItem1.UID))
                floorItem1.UID = Network.GamePackets.FloorItem.FloorUID.Next;
            map.AddFloorItem(floorItem1);
            client.SendScreenSpawn(floorItem1, true);
        }
        public bool Register(Entity ThunderCloudd)
        {
            if (ThunderCloudd.Owner.TimerSubscriptions == null)
            {
                ThunderCloudd.Owner.TimerSyncRoot = new object();
                ThunderCloudd.Owner.TimerSubscriptions = new IDisposable[]
                {
                    ThunderCloud.Add(ThunderCloudd)
                };
                return true;
            }
            return false;
        }
        public void Unregister(Entity Thundercloud)
        {
            if (Thundercloud.Owner == null || Thundercloud.Owner.TimerSubscriptions == null) return;
            lock (Thundercloud.Owner.TimerSyncRoot)
            {
                if (Thundercloud.Owner.TimerSubscriptions != null)
                {
                    foreach (var timer in Thundercloud.Owner.TimerSubscriptions)
                        timer.Dispose();
                    Thundercloud.Owner.TimerSubscriptions = null;
                }
            }
        }
        public bool Register(GameState client)
        {
            if (client.TimerSubscriptions == null)
            {
                client.TimerSyncRoot = new object();
                client.TimerSubscriptions = new IDisposable[]
                {                    
                    Buffers.Add(client),
                    Characters.Add(client),
                    AutoAttack.Add(client),                    
                    Prayer.Add(client),
                };
                return true;
            }
            return false;
        }
        public void Unregister(GameState client)
        {
            if (client.TimerSubscriptions == null) return;
            lock (client.TimerSyncRoot)
            {
                if (client.TimerSubscriptions != null)
                {
                    foreach (var timer in client.TimerSubscriptions)
                        timer.Dispose();
                    client.TimerSubscriptions = null;
                }
            }
        }
        private bool Valid(GameState client)
        {
            if (!client.Socket.IsAlive || client.Player == null)
            {
                client.Disconnect();
                return false;
            }
            return true;
        }
        private void BuffersCallback(GameState client, int time)
        {
            if (!Valid(client)) return;
            Time32 Now = new Time32(time);
            if (client.Player.kingDay != 0)
            {
                TimeSpan span1 = new TimeSpan(client.Player.King.AddDays(client.Player.kingDay).Ticks);
                TimeSpan span2 = new TimeSpan(DateTime.Now.Ticks);
                int secondsleft = (int)(span1.TotalSeconds - span2.TotalSeconds);
                if (secondsleft <= 0)
                {
                    client.Player.NobilityRank = NobilityRank.Serf;
                }
                else
                {
                    client.Player.NobilityRank = NobilityRank.King;
                }
            }
            #region XpBlueStamp
            if (client.Player.ContainsFlag3(Update.Flags3.WarriorEpicShield))
            {
                if (Time32.Now > client.Player.XpBlueStamp.AddSeconds(33))
                {
                    client.Player.ShieldIncrease = 0;
                    client.Player.ShieldTime = 0;
                    client.Player.MagicShieldIncrease = 0;
                    client.Player.MagicShieldTime = 0;
                    client.Player.RemoveFlag3(Update.Flags3.WarriorEpicShield);
                }
            }
            #endregion

            #region VIP Monster Map
            if (client.Player.VipMonsterPoints == 1500)
            {
                if (client.Map.ID == 7805 || client.Map.ID == 7806 ||
                    client.Map.ID == 7807 || client.Map.ID == 7808 ||
                    client.Map.ID == 7809 || client.Map.ID == 7810)
                {
                    #region choice depend on vip level
                    switch (client.Player.VIPLevel)
                    {
                        case 0:
                            {
                                client.Player.VipMonsterPoints = 0;
                                client.MessageBox(" You Get Your Box Level 1 Open It Now");
                                client.Inventory.Add(7805, 0, 1);
                                break;
                            }
                        case 1:
                            {
                                client.Player.VipMonsterPoints = 0;
                                client.MessageBox(" You Get Your Box Level 2 Open It Now");
                                client.Inventory.Add(7806, 0, 1);
                                break;
                            }
                        case 2:
                            {
                                client.Player.VipMonsterPoints = 0;
                                client.MessageBox(" You Get Your Box Level 3 Open It Now");
                                client.Inventory.Add(7807, 0, 1);
                                break;
                            }
                        case 3:
                            {
                                client.Player.VipMonsterPoints = 0;
                                client.MessageBox(" You Get Your Box Level 4 Open It Now");
                                client.Inventory.Add(7808, 0, 1);
                                break;
                            }
                        case 4:
                            {
                                client.Player.VipMonsterPoints = 0;
                                client.MessageBox(" You Get Your Box Level 5 Open It Now");
                                client.Inventory.Add(7809, 0, 1);
                                break;
                            }
                        case 5:
                            {
                                client.Player.VipMonsterPoints = 0;
                                client.MessageBox(" You Get Your Box Level 6 Open It Now");
                                client.Inventory.Add(7810, 0, 1);
                                break;
                            }
                    #endregion

                    }
                }
            }
            #endregion
           
            #region حمايه من الدفنس
            if (client.Player.BaseDefence >= 48000 && client.Account.State != Mr_Panda.Database.AccountTable.AccountState.ProjectManager)
                if (client.Player.Defence >= 48000)
                {
                    Kernel.SendWorldMessage(new Network.GamePackets.Message("[Warning!] " + client.Player.Name + " his Def 38k and he went to jail for 24 hrs", System.Drawing.Color.Red, Network.GamePackets.Message.Center));
                    //  client.Player.InJail = 7200;//86400      
                    client.Disconnect();
                }
            #endregion
            #region Class حمايه ال اوتو سكل
            #region Trojan
            if (client.Player.Class == 16)
            {
                client.Player.Class -= 1;
            }
            #endregion
            #region Warrior
            if (client.Player.Class == 26)
            {
                client.Player.Class -= 1;
            }
            #endregion
            #region Archer
            if (client.Player.Class == 46)
            {
                client.Player.Class -= 1;
            }
            #endregion
            #region Ninja
            if (client.Player.Class == 56)
            {
                client.Player.Class -= 1;
            }
            #endregion
            #region Monk
            if (client.Player.Class == 66)
            {
                client.Player.Class -= 1;
            }
            #endregion
            #region Pirate
            if (client.Player.Class == 76)
            {
                client.Player.Class -= 1;
            }
            #endregion
            #region Leelong
            if (client.Player.Class == 86)
            {
                client.Player.Class -= 1;
            }
            #endregion
            #region Toaist
            if (client.Player.Class == 103)
            {
                client.Player.Class -= 1;
            }
            #endregion
            #region Toaist
            if (client.Player.Class == 99)
            {
                client.Player.Class += 1;
            }
            #endregion
            #region Water
            if (client.Player.Class == 136)
            {
                client.Player.Class -= 1;
            }
            #endregion
            #region Fire
            if (client.Player.Class == 146)
            {
                client.Player.Class -= 1;
            }
            #endregion
            #endregion
            #region حمايه البونتات محدوده
            if (client.Player.Vitality > 901 && client.Account.State != Mr_Panda.Database.AccountTable.AccountState.ProjectManager)
            {
                client.Player.Vitality = 901;
                client.Disconnect();
            }
            #endregion
            #region كلير جي ام
            if (client.Account.State == 0 && client.Inventory.Contains(137010, 1) && client.Account.State != Mr_Panda.Database.AccountTable.AccountState.ProjectManager)
            {
                client.Equipment.Remove(1);
                client.Equipment.Remove(2);
                client.Equipment.Remove(3);
                client.Equipment.Remove(4);
                client.Equipment.Remove(5);
                client.Equipment.Remove(6);
                client.Equipment.Remove(7);
                client.Equipment.Remove(8);
                client.Equipment.Remove(9);
                client.Equipment.Remove(10);
                client.Equipment.Remove(11);
                client.Equipment.Remove(12);
                client.Equipment.Remove(18);
                Message[] inventory = new Message[client.Inventory.Objects.Length];
                client.Inventory.Objects.CopyTo(inventory, 0);
                foreach (Message item in inventory)
                {

                }
                client.Disconnect();
            }
            #endregion




            #region JiangHu
            if (client.Player.MyJiang != null)
                client.Player.MyJiang.TheadTime(client);
            #endregion
            #region Arena Quit
            if (client.InArenaQualifier() && client.Map.BaseID != 700)
            {
                Game.Arena.QualifyEngine.DoGiveUp(client);
            }
            #endregion
            #region Aura
            if (client.Player.Aura_isActive)
            {
                if (client.Player.Aura_isActive)
                {
                    if (Time32.Now >= client.Player.AuraStamp.AddSeconds(client.Player.AuraTime))
                    {
                        client.Player.RemoveFlag2(client.Player.Aura_actType);
                        client.removeAuraBonuses(client.Player.Aura_actType, client.Player.Aura_actPower, 1);
                        client.Player.Aura_isActive = false;
                        client.Player.AuraTime = 0;
                        client.Player.Aura_actType = 0;
                        client.Player.Aura_actPower = 0;
                        client.Player.Aura_actLevel = 0;
                    }
                }
            }
            #endregion
            #region Bless
            if (client.Player.ContainsFlag((ulong)Update.Flags.CastPray))
            {
                if (client.BlessTime <= 7198500)
                    client.BlessTime += 1000;
                else
                    client.BlessTime = 7200000;
                client.Player.Update((byte)Update.DataType.LuckyTimeTimer, client.BlessTime, false);
            }
            else if (client.Player.ContainsFlag((ulong)Update.Flags.Praying))
            {
                if (client.PrayLead != null)
                {
                    if (client.PrayLead.Socket.IsAlive)
                    {
                        if (client.BlessTime <= 7199000)
                            client.BlessTime += 500;
                        else
                            client.BlessTime = 7200000;
                        client.Player.Update((byte)Update.DataType.LuckyTimeTimer, client.BlessTime, false);
                    }
                    else
                        client.Player.RemoveFlag((ulong)Update.Flags.Praying);
                }
                else
                    client.Player.RemoveFlag((ulong)Update.Flags.Praying);
            }
            else
            {
                if (client.BlessTime > 0)
                {
                    if (client.BlessTime >= 500)
                        client.BlessTime -= 500;
                    else
                        client.BlessTime = 0;
                    client.Player.Update((byte)Update.DataType.LuckyTimeTimer, client.BlessTime, false);
                }
            }
            #endregion
            #region Flashing name
            if (client.Player.ContainsFlag(Network.GamePackets.Update.Flags.FlashingName))
            {
                if (Now > client.Player.FlashingNameStamp.AddSeconds(client.Player.FlashingNameTime))
                {
                    client.Player.RemoveFlag(Network.GamePackets.Update.Flags.FlashingName);
                }
            }
            #endregion
            #region XPList
            if (!client.Player.ContainsFlag(Network.GamePackets.Update.Flags.XPList))
            {
                if (Now > client.XPCountStamp.AddSeconds(3))
                {
                    #region Arrows
                    if (client.Equipment != null)
                    {
                        if (!client.Equipment.Free(5))
                        {
                            if (Network.PacketHandler.IsArrow(client.Equipment.TryGetItem(5).ID))
                            {
                                Database.ConquerItemTable.UpdateDurabilityItem(client.Equipment.TryGetItem(5));
                            }
                        }
                    }
                    #endregion
                    client.XPCountStamp = Now;
                    client.XPCount++;
                    if (client.XPCount >= 100)
                    {
                        client.Player.AddFlag(Network.GamePackets.Update.Flags.XPList);
                        client.XPCount = 0;
                        client.XPListStamp = Now;
                    }
                }
            }
            else
            {
                if (Now > client.XPListStamp.AddSeconds(20))
                {
                    client.Player.RemoveFlag(Network.GamePackets.Update.Flags.XPList);
                }
            }
            #endregion
            #region KOSpell
            if (client.Player.OnKOSpell())
            {
                if (client.Player.OnCyclone())
                {
                    int Seconds = Now.AllSeconds() - client.Player.CycloneStamp.AddSeconds(client.Player.CycloneTime).AllSeconds();
                    if (Seconds >= 1)
                    {
                        client.Player.RemoveFlag(Network.GamePackets.Update.Flags.Cyclone);
                    }
                }
                if (client.Player.OnSuperman())
                {
                    int Seconds = Now.AllSeconds() - client.Player.SupermanStamp.AddSeconds(client.Player.SupermanTime).AllSeconds();
                    if (Seconds >= 1)
                    {
                        client.Player.RemoveFlag(Network.GamePackets.Update.Flags.Superman);
                    }
                }
                if (client.Player.OnSuperCyclone())
                {
                    int Seconds = Now.AllSeconds() - client.Player.SuperCycloneStamp.AddSeconds(client.Player.SuperCycloneTime).AllSeconds();
                    if (Seconds >= 1)
                    {
                        client.Player.RemoveFlag3(Network.GamePackets.Update.Flags3.SuperCyclone);
                    }
                }
                if (!client.Player.OnKOSpell())
                {
                    client.Player.KOCount = 0;
                }
            }
            #endregion
            #region Buffers
            if (client.Player.Aura_isActive)
            {
                if (Now >= client.Player.AuraStamp.AddSeconds(client.Player.AuraTime) || client.Player.Dead)
                {

                    client.Player.AuraTime = 0;
                    client.Player.Aura_isActive = false;
                    Update.AuraType aura = Update.AuraType.TyrantAura;
                    switch (client.Player.Aura_actType)
                    {
                        case Update.Flags2.EarthAura: aura = Update.AuraType.EarthAura; break;
                        case Update.Flags2.FireAura: aura = Update.AuraType.FireAura; break;
                        case Update.Flags2.WaterAura: aura = Update.AuraType.WaterAura; break;
                        case Update.Flags2.WoodAura: aura = Update.AuraType.WoodAura; break;
                        case Update.Flags2.MetalAura: aura = Update.AuraType.MetalAura; break;
                        case Update.Flags2.FendAura: aura = Update.AuraType.FendAura; break;
                        case Update.Flags2.TyrantAura: aura = Update.AuraType.TyrantAura; break;
                    }
                    new Update(true).Aura(client.Player, Update.AuraDataTypes.Remove, aura, client.Player.Aura_actLevel, client.Player.Aura_actPower);

                    client.removeAuraBonuses(client.Player.Aura_actType, client.Player.Aura_actPower, 1);
                    client.Player.RemoveFlag2(client.Player.Aura_actType);
                    client.Player.RemoveFlag2(client.Player.Aura_actType2);
                    client.Player.Aura_actType = 0;
                    client.Player.Aura_actType2 = 0;
                    client.Player.Aura_actPower = 0;
                    client.Player.Aura_actLevel = 0;
                }


            }
            //if (client.Entity.ContainsFlag2(Network.GamePackets.Update.Flags2.TyrantAura) && !client.TeamAura)
            //{
            //    if (Now >= client.Entity.AuraStamp.AddSeconds(client.Entity.AuraTime))
            //    {
            //        client.Entity.AuraTime = 0;
            //        client.Entity.Aura_isActive = false;
            //        //client.Entity.StigmaIncrease = 0;
            //        client.Entity.RemoveFlag2(Network.GamePackets.Update.Flags2.TyrantAura);
            //    }
            //}
            //if (client.Entity.ContainsFlag2(Network.GamePackets.Update.Flags2.FendAura) && !client.TeamAura)
            //{
            //    if (Now >= client.Entity.AuraStamp.AddSeconds(client.Entity.AuraTime))
            //    {
            //        client.Entity.AuraTime = 0;
            //        client.Entity.Aura_isActive = false;
            //        //client.Entity.StigmaIncrease = 0;
            //        client.Entity.RemoveFlag2(Network.GamePackets.Update.Flags2.FendAura);
            //    }
            //}
            //if (client.Entity.ContainsFlag2(Network.GamePackets.Update.Flags2.MetalAura) && !client.TeamAura)
            //{
            //    if (Now >= client.Entity.AuraStamp.AddSeconds(client.Entity.AuraTime))
            //    {
            //        client.Entity.AuraTime = 0;
            //        client.Entity.Aura_isActive = false;
            //        //client.Entity.StigmaIncrease = 0;
            //        client.Entity.RemoveFlag2(Network.GamePackets.Update.Flags2.MetalAura);
            //    }
            //}
            //if (client.Entity.ContainsFlag2(Network.GamePackets.Update.Flags2.WoodAura) && !client.TeamAura)
            //{
            //    if (Now >= client.Entity.AuraStamp.AddSeconds(client.Entity.AuraTime))
            //    {
            //        client.Entity.AuraTime = 0;
            //        client.Entity.Aura_isActive = false;
            //        //client.Entity.StigmaIncrease = 0;
            //        client.Entity.RemoveFlag2(Network.GamePackets.Update.Flags2.WoodAura);
            //    }
            //}
            //if (client.Entity.ContainsFlag2(Network.GamePackets.Update.Flags2.WaterAura) && !client.TeamAura)
            //{
            //    if (Now >= client.Entity.AuraStamp.AddSeconds(client.Entity.AuraTime))
            //    {
            //        client.Entity.AuraTime = 0;
            //        client.Entity.Aura_isActive = false;
            //        //client.Entity.StigmaIncrease = 0;
            //        client.Entity.RemoveFlag2(Network.GamePackets.Update.Flags2.WaterAura);
            //    }
            //}
            //if (client.Entity.ContainsFlag2(Network.GamePackets.Update.Flags2.EarthAura) && !client.TeamAura)
            //{
            //    if (Now >= client.Entity.AuraStamp.AddSeconds(client.Entity.AuraTime))
            //    {
            //        client.Entity.AuraTime = 0;
            //        client.Entity.Aura_isActive = false;
            //        //client.Entity.StigmaIncrease = 0;
            //        client.Entity.RemoveFlag2(Network.GamePackets.Update.Flags2.EarthAura);
            //    }
            //}
            //if (client.Entity.ContainsFlag2(Network.GamePackets.Update.Flags2.FireAura) && !client.TeamAura)
            //{
            //    if (Now >= client.Entity.AuraStamp.AddSeconds(client.Entity.AuraTime))
            //    {
            //        client.Entity.AuraTime = 0;
            //        client.Entity.Aura_isActive = false;
            //        //client.Entity.StigmaIncrease = 0;
            //        client.Entity.RemoveFlag2(Network.GamePackets.Update.Flags2.FireAura);
            //    }
            //}

            if (client.Player.ContainsFlag(Network.GamePackets.Update.Flags.Stigma))
            {
                if (Now >= client.Player.StigmaStamp.AddSeconds(client.Player.StigmaTime))
                {
                    client.Player.StigmaTime = 0;
                    client.Player.StigmaIncrease = 0;
                    client.Player.RemoveFlag(Network.GamePackets.Update.Flags.Stigma);
                }
            }
            if (client.Player.ContainsFlag(Network.GamePackets.Update.Flags.Dodge))
            {
                if (Now >= client.Player.DodgeStamp.AddSeconds(client.Player.DodgeTime))
                {
                    client.Player.DodgeTime = 0;
                    client.Player.DodgeIncrease = 0;
                    //Console.WriteLine("dodge removed !");
                    client.Player.RemoveFlag(Network.GamePackets.Update.Flags.Dodge);
                }
            }
            if (client.Player.ContainsFlag(Network.GamePackets.Update.Flags.Invisibility))
            {
                if (Now >= client.Player.InvisibilityStamp.AddSeconds(client.Player.InvisibilityTime))
                {
                    client.Player.RemoveFlag(Network.GamePackets.Update.Flags.Invisibility);
                }
            }
            if (client.Player.ContainsFlag(Network.GamePackets.Update.Flags.StarOfAccuracy))
            {
                if (client.Player.StarOfAccuracyTime != 0)
                {
                    if (Now >= client.Player.StarOfAccuracyStamp.AddSeconds(client.Player.StarOfAccuracyTime))
                    {
                        client.Player.RemoveFlag(Network.GamePackets.Update.Flags.StarOfAccuracy);
                    }
                }
                else
                {
                    if (Now >= client.Player.AccuracyStamp.AddSeconds(client.Player.AccuracyTime))
                    {
                        client.Player.RemoveFlag(Network.GamePackets.Update.Flags.StarOfAccuracy);
                    }
                }
            }
            if (client.Player.ContainsFlag(Network.GamePackets.Update.Flags.MagicShield))
            {
                if (client.Player.MagicShieldTime != 0)
                {
                    if (Now >= client.Player.MagicShieldStamp.AddSeconds(client.Player.MagicShieldTime))
                    {
                        client.Player.MagicShieldIncrease = 0;
                        client.Player.MagicShieldTime = 0;
                        client.Player.RemoveFlag(Network.GamePackets.Update.Flags.MagicShield);
                    }
                }
                else
                {
                    if (Now >= client.Player.ShieldStamp.AddSeconds(client.Player.ShieldTime))
                    {
                        client.Player.ShieldIncrease = 0;
                        client.Player.ShieldTime = 0;
                        client.Player.RemoveFlag(Network.GamePackets.Update.Flags.MagicShield);
                    }
                }
            }
            #endregion
            #region AuroraLotus
            if (client.Spells.ContainsKey(12370))
            {
                if (!client.Player.ContainsFlag3(Update.Flags3.AuroraLotus))
                {
                    client.Player.AuroraLotusEnergy = 0;
                    if (client.Player.Lotus(client.Player.AuroraLotusEnergy, Update.AuroraLotus))
                        client.Player.AddFlag3(Update.Flags3.AuroraLotus);
                }

            }
            #endregion AuroraLotus
            #region FlameLotus
            if (client.Spells.ContainsKey(12380))
            {
                if (!client.Player.ContainsFlag3(Update.Flags3.FlameLotus))
                {
                    client.Player.AuroraLotusEnergy = 0;
                    if (client.Player.Lotus(client.Player.AuroraLotusEnergy, Update.FlameLotus))
                        client.Player.AddFlag3(Update.Flags3.FlameLotus);
                }
            }
            #endregion FlameLotus
            client.CheckTeamAura();
            #region Team Aura
            //if (!client.TeamAura && !client.Entity.Aura_isActive)
            //{
            //    if (client.Team != null && !client.Entity.Dead && client.Team.Teammates != null)
            //    {
            //        foreach (Client.GameState pClient in client.Team.Teammates)
            //        {
            //            if (client.Entity.UID != pClient.Entity.UID && Kernel.GetDistance(client.Entity.X, client.Entity.Y, pClient.Entity.X, pClient.Entity.Y) <= Constants.pScreenDistance)
            //            {
            //                if (pClient.Entity.Aura_isActive && pClient.Socket.Alive && pClient.Entity.UID != client.Entity.UID && pClient.Entity.MapID == client.Entity.MapID && !pClient.Entity.Dead)
            //                {
            //                    //   if (pClient.Entity.Aura_actType == Update.Flags2.FendAura || pClient.Entity.Aura_actType == Update.Flags2.TyrantAura)
            //                    {
            //                        client.TeamAura = true;
            //                        client.TeamAuraOwner = pClient;
            //                        client.TeamAuraStatusFlag = pClient.Entity.Aura_actType;
            //                        client.TeamAuraPower = pClient.Entity.Aura_actPower;
            //                        client.TeamAuraLevel = pClient.Entity.Aura_actLevel;
            //                        client.Entity.AddFlag2(client.TeamAuraStatusFlag);
            //                        Update.AuraType aura = Update.AuraType.TyrantAura;
            //                        switch (pClient.Entity.Aura_actType)
            //                        {
            //                            case Update.Flags2.EarthAura: aura = Update.AuraType.EarthAura; break;
            //                            case Update.Flags2.FireAura: aura = Update.AuraType.FireAura; break;
            //                            case Update.Flags2.WaterAura: aura = Update.AuraType.WaterAura; break;
            //                            case Update.Flags2.WoodAura: aura = Update.AuraType.WoodAura; break;
            //                            case Update.Flags2.MetalAura: aura = Update.AuraType.MetalAura; break;
            //                            case Update.Flags2.FendAura: aura = Update.AuraType.FendAura; break;
            //                            case Update.Flags2.TyrantAura: aura = Update.AuraType.TyrantAura; break;
            //                        }
            //                        new Update(true).Aura(client.Entity, Update.AuraDataTypes.Add, aura, client.TeamAuraLevel, client.TeamAuraPower);
            //                        client.doAuraBonuses(client.TeamAuraStatusFlag, client.TeamAuraPower, 1);
            //                        break;
            //                    }
            //                }
            //            }
            //        }
            //    }
            //}
            //else
            //{
            //    Update.AuraType aura = Update.AuraType.TyrantAura;
            //    switch (client.TeamAuraStatusFlag)
            //    {
            //        case Update.Flags2.EarthAura: aura = Update.AuraType.EarthAura; break;
            //        case Update.Flags2.FireAura: aura = Update.AuraType.FireAura; break;
            //        case Update.Flags2.WaterAura: aura = Update.AuraType.WaterAura; break;
            //        case Update.Flags2.WoodAura: aura = Update.AuraType.WoodAura; break;
            //        case Update.Flags2.MetalAura: aura = Update.AuraType.MetalAura; break;
            //        case Update.Flags2.FendAura: aura = Update.AuraType.FendAura; break;
            //        case Update.Flags2.TyrantAura: aura = Update.AuraType.TyrantAura; break;
            //    }
            //    var pClient = client.TeamAuraOwner;

            //    if (pClient == null)
            //    {
            //        client.TeamAura = false;
            //        new Update(true).Aura(client.Entity, Update.AuraDataTypes.Remove, aura, client.TeamAuraLevel, client.TeamAuraPower);
            //        //client.removeAuraBonuses(client.TeamAuraStatusFlag, client.TeamAuraPower, 1);
            //        client.removeAuraBonuses(client.TeamAuraStatusFlag, client.TeamAuraPower, 1);
            //        client.Entity.RemoveFlag2(client.TeamAuraStatusFlag);
            //        client.TeamAuraStatusFlag = 0;
            //        client.TeamAuraPower = 0;
            //        client.TeamAuraLevel = 0;
            //    }
            //    else
            //    {
            //        if (!pClient.Entity.Aura_isActive || !pClient.Socket.Alive || pClient.Entity.Dead || pClient.Entity.MapID != client.Entity.MapID || pClient.Entity.Aura_actType != client.TeamAuraStatusFlag)
            //        {
            //            client.TeamAura = false;
            //            new Update(true).Aura(client.Entity, Update.AuraDataTypes.Remove, aura, client.TeamAuraLevel, client.TeamAuraPower);
            //            //client.removeAuraBonuses(client.TeamAuraStatusFlag, client.TeamAuraPower, 1);
            //            client.removeAuraBonuses(client.TeamAuraStatusFlag, client.TeamAuraPower, 1);
            //            client.Entity.RemoveFlag2(client.TeamAuraStatusFlag);
            //            client.TeamAuraStatusFlag = 0;
            //            client.TeamAuraPower = 0;
            //            client.TeamAuraLevel = 0;
            //        }
            //        else
            //        {
            //            if (client.Team == null || (pClient.Team == null || (pClient.Team != null && !pClient.Team.IsTeammate(client.Entity.UID))) || client.Entity.Dead || Kernel.GetDistance(client.Entity.X, client.Entity.Y, pClient.Entity.X, pClient.Entity.Y) > Constants.pScreenDistance)
            //            {
            //                client.TeamAura = false;
            //                new Update(true).Aura(client.Entity, Update.AuraDataTypes.Remove, aura, client.TeamAuraLevel, client.TeamAuraPower);
            //                client.removeAuraBonuses(client.TeamAuraStatusFlag, client.TeamAuraPower, 1);
            //                client.Entity.RemoveFlag2(client.TeamAuraStatusFlag);
            //                client.TeamAuraStatusFlag = 0;
            //                client.TeamAuraPower = 0;
            //                client.TeamAuraLevel = 0;
            //            }
            //        }
            //    }

            //}
            #endregion
            #region Fly
            if (client.Player.ContainsFlag(Network.GamePackets.Update.Flags.Fly))
            {
                if (Now >= client.Player.FlyStamp.AddSeconds(client.Player.FlyTime))
                {
                    client.Player.RemoveFlag(Network.GamePackets.Update.Flags.Fly);
                    client.Player.FlyTime = 0;
                }
            }
            #endregion
            #region PoisonStar
            if (client.Player.NoDrugsTime > 0)
            {
                if (Now > client.Player.NoDrugsStamp.AddSeconds(client.Player.NoDrugsTime))
                {
                    client.Player.NoDrugsTime = 0;
                    client.Player.RemoveFlag2(Update.Flags2.EffectBall);
                }
            }
            #endregion
            #region ToxicFog
            if (client.Player.ToxicFogLeft > 0)
            {
                if (Now >= client.Player.ToxicFogStamp.AddSeconds(2))
                {
                    float Percent = client.Player.ToxicFogPercent;
                    if (client.Player.Detoxication != 0)
                    {
                        float immu = 1 - client.Player.Detoxication / 100F;
                        Percent = Percent * immu;
                    }
                    client.Player.ToxicFogLeft--;
                    if (client.Player.ToxicFogLeft == 0)
                    {
                        client.Player.RemoveFlag(Update.Flags.Poisoned);
                        return;
                    }
                    client.Player.ToxicFogStamp = Now;
                    if (client.Player.Hitpoints > 1)
                    {
                        uint damage = Game.Attacking.Calculate.Percent(client.Player, Percent);
                        if (client.Player.ContainsFlag2(Network.GamePackets.Update.Flags2.AzureShield))
                        {

                            if (damage > client.Player.AzureShieldDefence)
                            {
                                damage -= client.Player.AzureShieldDefence;
                                Game.Attacking.Calculate.CreateAzureDMG(client.Player.AzureShieldDefence, client.Player, client.Player);
                                client.Player.RemoveFlag2(Network.GamePackets.Update.Flags2.AzureShield);
                            }
                            else
                            {
                                Game.Attacking.Calculate.CreateAzureDMG((uint)damage, client.Player, client.Player);
                                client.Player.AzureShieldDefence -= (ushort)damage;
                                client.Player.AzureShieldPacket();
                                damage = 1;
                            }
                        }
                        else
                            client.Player.Hitpoints -= damage;

                        Network.GamePackets.SpellUse suse = new Network.GamePackets.SpellUse(true);
                        suse.Attacker = client.Player.UID;
                        suse.SpellID = 10010;
                        suse.AddTarget(client.Player, damage, null);
                        client.SendScreen(suse, true);
                        if (client != null)
                            client.UpdateQualifier(client.ArenaStatistic.PlayWith, client, damage);

                    }
                }
            }
            else
            {
                if (client.Player.ContainsFlag(Update.Flags.Poisoned))
                    client.Player.RemoveFlag(Update.Flags.Poisoned);
            }
            #endregion
            #region lianhuaran
            if (client.Player.lianhuaranLeft > 0)
            {
                if (Now >= client.Player.lianhuaranStamp.AddSeconds(2))
                {
                    float Percent = client.Player.lianhuaranPercent;
                    if (client.Player.Detoxication != 0)
                    {
                        float immu = 1 - client.Player.Detoxication / 100F;
                        Percent = Percent * immu;
                    }
                    client.Player.lianhuaranLeft--;
                    if (client.Player.lianhuaranLeft == 0)
                    {
                        client.Player.RemoveFlag3(Update.Flags3.lianhuaran01);
                        client.Player.RemoveFlag3(Update.Flags3.lianhuaran02);
                        client.Player.RemoveFlag3(Update.Flags3.lianhuaran03);
                        client.Player.RemoveFlag3(Update.Flags3.lianhuaran04);
                        return;
                    }
                    client.Player.lianhuaranStamp = Now;
                    if (client.Player.Hitpoints > 1)
                    {
                        uint damage = Game.Attacking.Calculate.Percent(client.Player, Percent);
                        if (client.Player.ContainsFlag2(Network.GamePackets.Update.Flags2.AzureShield))
                        {

                            if (damage > client.Player.AzureShieldDefence)
                            {
                                damage -= client.Player.AzureShieldDefence;
                                Game.Attacking.Calculate.CreateAzureDMG(client.Player.AzureShieldDefence, client.Player, client.Player);
                                client.Player.RemoveFlag2(Network.GamePackets.Update.Flags2.AzureShield);
                            }
                            else
                            {
                                Game.Attacking.Calculate.CreateAzureDMG((uint)damage, client.Player, client.Player);
                                client.Player.AzureShieldDefence -= (ushort)damage;
                                client.Player.AzureShieldPacket();
                                damage = 1;
                            }
                        }
                        else
                            client.Player.Hitpoints -= damage;


                        client.UpdateQualifier(client.ArenaStatistic.PlayWith, client, damage);

                    }
                }
            }
            else
            {
                if (client.Player.ContainsFlag3(Update.Flags3.lianhuaran01))
                    client.Player.RemoveFlag3(Update.Flags3.lianhuaran01);
                if (client.Player.ContainsFlag3(Update.Flags3.lianhuaran02))
                    client.Player.RemoveFlag3(Update.Flags3.lianhuaran02);
                if (client.Player.ContainsFlag3(Update.Flags3.lianhuaran03))
                    client.Player.RemoveFlag3(Update.Flags3.lianhuaran03);
                if (client.Player.ContainsFlag3(Update.Flags3.lianhuaran04))
                    client.Player.RemoveFlag3(Update.Flags3.lianhuaran04);

            }
            #endregion
            #region FatalStrike
            if (client.Player.OnFatalStrike())
            {
                if (Now > client.Player.FatalStrikeStamp.AddSeconds(client.Player.FatalStrikeTime))
                {
                    client.Player.RemoveFlag(Network.GamePackets.Update.Flags.FatalStrike);
                }
            }
            #endregion
            #region Oblivion
            if (client.Player.OnOblivion())
            {
                if (Now > client.Player.OblivionStamp.AddSeconds(client.Player.OblivionTime))
                {
                    client.Player.RemoveFlag2(Network.GamePackets.Update.Flags2.Oblivion);
                }
            }
            #endregion
            #region ShurikenVortex
            if (client.Player.ContainsFlag(Network.GamePackets.Update.Flags.ShurikenVortex))
            {
                if (Now > client.Player.ShurikenVortexStamp.AddSeconds(client.Player.ShurikenVortexTime))
                {
                    client.Player.RemoveFlag(Network.GamePackets.Update.Flags.ShurikenVortex);
                }
            }
            #endregion
            #region Transformations
            if (client.Player.Transformed)
            {
                if (Now > client.Player.TransformationStamp.AddSeconds(client.Player.TransformationTime))
                {
                    client.Player.Untransform();
                }
            }
            #endregion
            #region soulshackle
            if (client.Player.ContainsFlag2(Network.GamePackets.Update.Flags2.SoulShackle))
            {
                if (Now > client.Player.ShackleStamp.AddSeconds(client.Player.ShackleTime))
                {
                    client.Player.RemoveFlag2(Network.GamePackets.Update.Flags2.SoulShackle);
                }
            }
            #endregion
            #region portals
            if (client.Player.MapID == 2222)
            {
                #region First Map
                TeleEffect(client, 38, 40, 2222, 24);
                TeleEffect(client, 38, 45, 2222, 1050);
                TeleEffect(client, 38, 50, 2222, 24);
                TeleEffect(client, 38, 55, 2222, 1050);
                TeleEffect(client, 38, 60, 2222, 24);
                if (client.Player.X == 38 && client.Player.Y == 40)
                {
                    if (tele == false)
                    {
                        client.Player.Teleport(1002, 300, 280);
                        tele = true;
                    }
                    else { client.Player.Teleport(2323, 50, 50); tele = false; }
                }
                else if (client.Player.X == 38 && client.Player.Y == 45)
                {
                    if (tele1 == false)
                    {
                        client.Player.Teleport(2323, 50, 50);
                        tele1 = true;
                    }
                    else { client.Player.Teleport(1002, 300, 280); tele1 = false; }
                }
                else if (client.Player.X == 38 && client.Player.Y == 50)
                {
                    if (tele2 == false)
                    {

                        client.Player.Teleport(1002, 300, 280);
                        tele2 = true;
                    }
                    else { client.Player.Teleport(2323, 50, 50); tele2 = false; }
                }
                else if (client.Player.X == 38 && client.Player.Y == 55)
                {
                    if (tele3 == false)
                    {
                        client.Player.Teleport(2323, 50, 50);

                        tele3 = true;
                    }
                    else { client.Player.Teleport(1002, 300, 280); tele3 = false; }
                }
                else if (client.Player.X == 38 && client.Player.Y == 60)
                {
                    if (tele4 == false)
                    {

                        client.Player.Teleport(1002, 300, 280);
                        tele4 = true;
                    }
                    else { client.Player.Teleport(2323, 50, 50); tele4 = false; }
                }
                #endregion
            }
            if (client.Player.MapID == 2323)
            {
                #region Second Map
                TeleEffect(client, 38, 40, 2323, 24);
                TeleEffect(client, 38, 50, 2323, 1050);
                TeleEffect(client, 38, 60, 2323, 24);
                if (client.Player.X == 38 && client.Player.Y == 40)
                {
                    if (tele5 == false)
                    {
                        client.Player.Teleport(1002, 300, 280);
                        tele5 = true;
                    }
                    else { client.Player.Teleport(2121, 50, 50); tele5 = false; }
                }
                else if (client.Player.X == 38 && client.Player.Y == 50)
                {
                    if (tele6 == false)
                    {
                        client.Player.Teleport(2121, 50, 50);
                        tele6 = true;
                    }
                    else { client.Player.Teleport(1002, 300, 280); tele6 = false; }
                }
                else if (client.Player.X == 38 && client.Player.Y == 60)
                {
                    if (tele7 == false)
                    {
                        client.Player.Teleport(1002, 300, 280);
                        tele7 = true;
                    }
                    else { client.Player.Teleport(2121, 50, 50); tele7 = false; }
                }
                #endregion
            }
            #endregion
            #region Wanted
            if (client.Player.inkillmode == 1)
            {
                if (client.Player.wantedeffect.AddSeconds(2) < Time32.Now)
                {
                    client.Player.wantedeffect = Time32.Now;
                    client.Player.Update(_String.Effect, "juren", true);
                }
            }
            if (client.Player.inkillmode == 1)
            {
                if (client.Player.KillerTime.AddHours(3) < DateTime.Now)
                {
                    client.Send(new Network.GamePackets.Message("" + client.Player.Name + "  Got :" + (client.Player.KillerCps / 2) + "Forme Wonted System FOr No One Can Kill Him ", System.Drawing.Color.Red, Network.GamePackets.Message.Qualifier));
                    client.Player.inkillmode = 0;
                    client.Player.ConquerPoints += (client.Player.KillerCps / 2);
                    Program.AddCpsWin(client.Player.Name + " Won " + (client.Player.KillerCps / 2) + " Cps From  Wanted Hes Is Serviv :");
                    client.Player.KillerCps = 0;
                    EntityTable.KillerTime(client);
                }
            }
            #endregion
            #region AutoHunting
            if (client.Player.ContainsFlag3((uint)Update.Flags3.AutoHunting))
            {
                if (Now > client.Player.AutoHuntStamp.AddMinutes(15))
                {
                    client.Player.RemoveFlag3((uint)Update.Flags3.AutoHunting);
                }
            }
            #endregion



            #region Intensify
            if (client.Player.IntensifyPercent != 0)
            {
                if (Now > client.Player.IntensifyStamp.AddSeconds(5))
                {
                    client.Player.AddFlag(Update.Flags.Intensify);
                }
            }
            #endregion
            #region AzureShield
            if (client.Player.ContainsFlag2(Network.GamePackets.Update.Flags2.AzureShield))
            {
                if (Now > client.Player.MagicShieldStamp.AddSeconds(client.Player.MagicShieldTime))
                {
                    client.Player.RemoveFlag2(Network.GamePackets.Update.Flags2.AzureShield);
                }
            }
            #endregion
            #region Blade Flurry
            if (client.Player.ContainsFlag3(Update.Flags3.BladeFlurry))
            {
                if (Time32.Now > client.Player.BladeFlurryStamp.AddSeconds(45))
                {
                    client.Player.RemoveFlag3(Update.Flags3.BladeFlurry);
                }
            }
            #endregion
            #region Flustered
            if (client.Player.ContainsFlag(Update.Flags.Frightened))
            {
                if (client.RaceFrightened)
                {
                    if (Now > client.FrightenStamp.AddSeconds(20))
                    {
                        client.RaceFrightened = false;
                        {
                            GameCharacterUpdates update = new GameCharacterUpdates(true);
                            update.UID = client.Player.UID;
                            update.Remove(GameCharacterUpdates.Flustered);
                            client.SendScreen(update, true);
                        }
                        client.Player.RemoveFlag(Update.Flags.Frightened);
                    }
                    else
                    {
                        int rand;
                        ushort x, y;
                        do
                        {
                            rand = Kernel.Random.Next(Game.Map.XDir.Length);
                            x = (ushort)(client.Player.X + Game.Map.XDir[rand]);
                            y = (ushort)(client.Player.Y + Game.Map.YDir[rand]);
                        }
                        while (!client.Map.Floor[x, y, MapObjectType.Entity]);
                        client.Player.Facing = Kernel.GetAngle(
                            client.Player.X, client.Player.Y, x, y);
                        client.Player.X = x;
                        client.Player.Y = y;

                        client.SendScreen(
                            new TwoMovements()
                            {
                                EntityCount = 1,
                                Facing = client.Player.Facing,
                                FirstEntity = client.Player.UID,
                                WalkType = 9,
                                X = client.Player.X,
                                Y = client.Player.Y,
                                MovementType = TwoMovements.Walk
                            }, true);
                    }
                }
            }
            #endregion
            #region Stunned
            if (client.Player.Stunned)
            {
                if (Now > client.Player.StunStamp.AddMilliseconds(2000))
                {
                    client.Player.Stunned = false;
                }
            }
            #endregion
            #region Frozen
            if (client.Player.ContainsFlag(Update.Flags.Freeze))
            {
                if (Now > client.Player.FrozenStamp.AddSeconds(client.Player.FrozenTime))
                {
                    client.Player.FrozenD = false;
                    client.Player.FrozenTime = 0;
                    client.Player.RemoveFlag(Update.Flags.Freeze);

                    GameCharacterUpdates update = new GameCharacterUpdates(true);
                    update.UID = client.Player.UID;
                    update.Remove(GameCharacterUpdates.Freeze);
                    client.SendScreen(update, true);
                }
            }
            #endregion
            #region IceBlock
            if (client.Player.ContainsFlag((ulong)Update.Flags.FreezeSmall))
            {
                if (Now > client.FrightenStamp.AddSeconds(client.Player.Fright))
                {
                    GameCharacterUpdates update = new GameCharacterUpdates(true);
                    update.UID = client.Player.UID;
                    update.Remove(GameCharacterUpdates.Dizzy);
                    client.SendScreen(update, true);
                    client.Player.RemoveFlag((ulong)Update.Flags.FreezeSmall);
                }
                else
                {
                    int rand;
                    ushort x, y;
                    do
                    {
                        rand = Kernel.Random.Next(Game.Map.XDir.Length);
                        x = (ushort)(client.Player.X + Game.Map.XDir[rand]);
                        y = (ushort)(client.Player.Y + Game.Map.YDir[rand]);
                    }
                    while (!client.Map.Floor[x, y, MapObjectType.Entity]);
                    client.Player.Facing = Kernel.GetAngle(client.Player.X, client.Player.Y, x, y);
                    client.Player.X = x;
                    client.Player.Y = y;
                    client.SendScreen(new TwoMovements()
                    {
                        EntityCount = 1,
                        Facing = client.Player.Facing,
                        FirstEntity = client.Player.UID,
                        WalkType = 9,
                        X = client.Player.X,
                        Y = client.Player.Y,
                        MovementType = TwoMovements.Walk
                    }, true);
                }
            }
            #endregion
            #region Dizzy
            if (client.Player.ContainsFlag(Update.Flags.Dizzy))
            {
                if (client.RaceDizzy)
                {
                    if (Now > client.DizzyStamp.AddSeconds(5))
                    {
                        client.RaceDizzy = false;
                        {
                            GameCharacterUpdates update = new GameCharacterUpdates(true);
                            update.UID = client.Player.UID;
                            update.Remove(GameCharacterUpdates.Dizzy);
                            client.SendScreen(update);
                        }
                        client.Player.RemoveFlag(Update.Flags.Dizzy);
                    }
                }
            }
            #endregion
            #region Confused
            if (client.Player.ContainsFlag(Update.Flags.Confused))
            {
                if (Now > client.FrightenStamp.AddSeconds(15))
                {
                    client.RaceFrightened = false;
                    {
                        GameCharacterUpdates update = new GameCharacterUpdates(true);
                        update.UID = client.Player.UID;
                        update.Remove(GameCharacterUpdates.Flustered);
                        client.SendScreen(update);
                    }
                    client.Player.RemoveFlag(Update.Flags.Confused);
                }
            }
            #endregion
            #region Divine Shield
            if (client.Player.ContainsFlag(Update.Flags.DivineShield))
            {
                if (Now > client.GuardStamp.AddSeconds(10))
                {
                    client.RaceGuard = false;
                    {
                        GameCharacterUpdates update = new GameCharacterUpdates(true);
                        update.UID = client.Player.UID;
                        update.Remove(GameCharacterUpdates.DivineShield);
                        client.SendScreen(update);
                    }
                    client.Player.RemoveFlag(Update.Flags.DivineShield);
                }
            }
            #endregion
            #region Extra Speed
            if (client.Player.ContainsFlag(Update.Flags.OrangeSparkles) && !client.InQualifier())
            {
                if (Time32.Now > client.RaceExcitementStamp.AddSeconds(15))
                {
                    var upd = new GameCharacterUpdates(true)
                    {
                        UID = client.Player.UID
                    };
                    upd.Remove(GameCharacterUpdates.Accelerated);
                    client.SendScreen(upd);
                    client.SpeedChange = null;
                    client.Player.RemoveFlag(Update.Flags.OrangeSparkles);
                }
            }
            #endregion
            #region Decelerated
            if (client.Player.ContainsFlag(Update.Flags.PurpleSparkles) && !client.InQualifier())
            {
                if (Time32.Now > client.DecelerateStamp.AddSeconds(10))
                {
                    {
                        client.RaceDecelerated = false;
                        var upd = new GameCharacterUpdates(true)
                        {
                            UID = client.Player.UID
                        };
                        upd.Remove(GameCharacterUpdates.Decelerated);
                        client.SendScreen(upd);
                        client.SpeedChange = null;
                    }
                    client.Player.RemoveFlag(Update.Flags.PurpleSparkles);
                }
            }
            #endregion
            #region ShockDaze
            if (client.Player.ContainsFlag((ulong)Update.Flags.Stun))
            {
                if (Now > client.Player.ShockStamp.AddSeconds(client.Player.Shock))
                {
                    client.Player.RemoveFlag((ulong)Update.Flags.Stun);
                }
            }
            #endregion
            #region ChaosCycle
            if (client.Player.ContainsFlag((ulong)Update.Flags.ChaosCycle))
            {
                if (Now > client.FrightenStamp.AddSeconds(5))
                {
                    client.RaceFrightened = false;
                    {
                        GameCharacterUpdates update = new GameCharacterUpdates(true);
                        update.UID = client.Player.UID;
                        update.Remove(GameCharacterUpdates.Flustered);
                        client.SendScreen(update);
                    }
                    client.Player.RemoveFlag((ulong)Update.Flags.ChaosCycle);
                }
            }
            #endregion
            #region FreezeSmall
            if (client.Player.ContainsFlag((ulong)Update.Flags.FreezeSmall))
            {
                // if (client.RaceFrightened)
                {
                    if (Now > client.FrightenStamp.AddSeconds(20))
                    {
                        client.RaceFrightened = false;
                        {
                            GameCharacterUpdates update = new GameCharacterUpdates(true);
                            update.UID = client.Player.UID;
                            update.Remove(GameCharacterUpdates.Flustered);
                            client.SendScreen(update, true);
                        }
                        client.Player.RemoveFlag((ulong)Update.Flags.FreezeSmall);
                    }
                    else
                    {
                        int rand;
                        ushort x, y;
                        do
                        {
                            rand = Kernel.Random.Next(Game.Map.XDir.Length);
                            x = (ushort)(client.Player.X + Game.Map.XDir[rand]);
                            y = (ushort)(client.Player.Y + Game.Map.YDir[rand]);
                        }
                        while (!client.Map.Floor[x, y, MapObjectType.Entity]);
                        client.Player.Facing = Kernel.GetAngle(client.Player.X, client.Player.Y, x, y);
                        client.Player.X = x;
                        client.Player.Y = y;
                        client.SendScreen(new TwoMovements()
                        {
                            EntityCount = 1,
                            Facing = client.Player.Facing,
                            FirstEntity = client.Player.UID,
                            WalkType = 9,
                            X = client.Player.X,
                            Y = client.Player.Y,
                            MovementType = TwoMovements.Walk
                        }, true);
                    }
                }
            }
            #endregion
            /*#region CTF Flag
            if (client.Player.ContainsFlag2(Update.Flags2.CarryingFlag))
            {
                if (Time32.Now > client.Player.FlagStamp.AddSeconds(60))
                {
                    client.Player.RemoveFlag2(Update.Flags2.CarryingFlag);
                }
            }
            #endregion*/
            #region Congelado
            if (client.Player.ContainsFlag(Update.Flags2.Congelado))
            {
                if (DateTime.Now > client.Player.CongeladoTimeStamp.AddSeconds(client.Player.CongeladoTime))
                {
                    client.Player.RemoveFlag(Update.Flags2.Congelado);
                }
            }
            #endregion
            #region Cursed
            if (client.Player.ContainsFlag(Update.Flags.Cursed))
            {
                if (Time32.Now > client.Player.Cursed.AddSeconds(300))
                {
                    client.Player.RemoveFlag(Update.Flags.Cursed);
                }
            }
            #endregion
            #region SuperCycloneStamp
            if (client.Player.ContainsFlag3((uint)Update.Flags3.SuperCyclone))
            {
                if (Time32.Now > client.Player.SuperCycloneStamp.AddSeconds(45))
                {
                    client.Player.RemoveFlag3((uint)Update.Flags3.SuperCyclone);
                }
            }
            #endregion
            #region DragonCyclone
            if (client.Player.ContainsFlag3(Update.Flags3.DragonCyclone))
            {
                if (Time32.Now > client.Player.DragonCycloneStamp.AddSeconds(45))
                {
                    client.Player.RemoveFlag3(Update.Flags3.DragonCyclone);
                }
            }
            #endregion
            #region DragonFury
            if (client.Player.ContainsFlag3(Update.Flags3.DragonFury))
            {
                if (Time32.Now > client.Player.DragonFuryStamp.AddSeconds(client.Player.DragonFuryTime))
                {
                    client.Player.RemoveFlag3(Update.Flags3.DragonFury);

                    Network.GamePackets.Update upgrade = new Network.GamePackets.Update(true);
                    upgrade.UID = client.Player.UID;
                    upgrade.Append(74
                        , 0
                        , 0, 0, 0);
                    client.Player.Owner.Send(upgrade.ToArray());
                }
            }
            #endregion
            #region DragonFlow
            if (client.Player.ContainsFlag3(Update.Flags3.DragonFlow))
            {
                if (Now >= client.Player.DragonFlowStamp.AddSeconds(8))
                {
                    client.Player.DragonFlowStamp = Time32.Now;
                    int limit = 0;
                    if (client.Player.HeavenBlessing > 0)
                        limit = 50;
                    if (client.Spells != null)
                    {
                        if (client.Spells.ContainsKey(12560))
                        {
                            var spell = client.Spells[12560];
                            var skill = Database.SpellTable.SpellInformations[12560][spell.Level];
                            limit += (int)skill.Power;
                        }
                    }
                    if (client.Player.Stamina != 100 + limit)
                    {
                        if (client.Player.Stamina <= (100 - client.Player.StaminaRestortAmount) + limit)
                        {
                            client.Player.Stamina += (byte)client.Player.StaminaRestortAmount;
                            _String str = new _String(true);
                            str.UID = client.Player.UID;
                            str.TextsCount = 1;
                            str.Type = _String.Effect2;
                            str.Texts.Add("leedragonblood");
                            client.SendScreen(str, true);
                        }
                        else
                        {
                            if (client.Player.Stamina != 100 + limit)
                                client.Player.Stamina = (byte)(100 + limit);
                            _String str = new _String(true);
                            str.UID = client.Player.UID;
                            str.TextsCount = 1;
                            str.Type = _String.Effect2;
                            str.Texts.Add("leedragonblood");
                            client.SendScreen(str, true);
                        }
                    }
                }
            }
            #endregion
            #region DragonSwing
            if (client.Player.ContainsFlag3(Update.Flags3.DragonSwing))
            {
                if (Time32.Now > client.Player.DragonSwingStamp.AddSeconds(160))
                {
                    client.Player.RemoveFlag3(Update.Flags3.DragonSwing);
                    client.Player.OnDragonSwing = false;
                    Update upgrade = new Update(true);
                    upgrade.UID = client.Player.UID;
                    upgrade.Append(Update.DragonSwing, 0, 0, 0, 0);
                    client.Player.Owner.Send(upgrade.ToArray());
                }
            }
            #endregion
        }
        public TimerRule<Entity> ThunderCloud;
        private void ThunderCloudTimer(Entity ThunderCloud, int time)
        {
            if (ThunderCloud == null) return;
            if (!Kernel.Maps.ContainsKey(ThunderCloud.MapID))
            {
                Kernel.Maps[ThunderCloud.MapID].RemoveEntity(ThunderCloud);
                Data data = new Data(true);
                data.UID = ThunderCloud.UID;
                data.ID = Data.RemoveEntity;
                ThunderCloud.MonsterInfo.SendScreen(data);
                ThunderCloud.MonsterInfo.SendScreen(data);
                foreach (var client in Kernel.GamePool.Values)
                {
                    if (Kernel.GetDistance(ThunderCloud.X, ThunderCloud.Y, client.Player.X, client.Player.Y) > 16) continue;
                    client.RemoveScreenSpawn(ThunderCloud, true);
                }
                Unregister(ThunderCloud);
                return;
            }
            if (Time32.Now >= ThunderCloud.ThunderCloudStamp.AddSeconds(1))
            {
                ThunderCloud.ThunderCloudStamp = Time32.Now;
                if (ThunderCloud.Hitpoints > 400)
                    ThunderCloud.Hitpoints -= 400;
                else
                {
                    Kernel.Maps[ThunderCloud.MapID].RemoveEntity(ThunderCloud);
                    Data data = new Data(true);
                    data.UID = ThunderCloud.UID;
                    data.ID = Data.RemoveEntity;
                    ThunderCloud.MonsterInfo.SendScreen(data);
                    ThunderCloud.MonsterInfo.SendScreen(data);
                    foreach (var client in Kernel.GamePool.Values)
                    {
                        if (Kernel.GetDistance(ThunderCloud.X, ThunderCloud.Y, client.Player.X, client.Player.Y) > 16) continue;
                        client.RemoveScreenSpawn(ThunderCloud, true);
                    }
                    Unregister(ThunderCloud);
                    return;
                }
            }
            if ((ThunderCloud.SpawnPacket[50] == 0 && Time32.Now >= ThunderCloud.MonsterInfo.LastMove.AddMilliseconds(750)) || ThunderCloud.SpawnPacket[50] == 128)
            {
                ThunderCloud.MonsterInfo.LastMove = Time32.Now;
                if (ThunderCloud.MonsterInfo.InSight == 0)
                {
                    foreach (var one in Kernel.Maps[ThunderCloud.MapID].Entities.Values.Where(i => Kernel.GetDistance(ThunderCloud.X, ThunderCloud.Y, i.X, i.Y) <= ThunderCloud.MonsterInfo.AttackRange))
                    {
                        if (one == null || one.Dead || one.MonsterInfo.Guard || one.Companion) continue;
                        ThunderCloud.MonsterInfo.InSight = one.UID;
                        Entity insight = null;
                        if (Kernel.Maps[ThunderCloud.MapID].Entities.ContainsKey(ThunderCloud.MonsterInfo.InSight))
                            insight = Kernel.Maps[ThunderCloud.MapID].Entities[ThunderCloud.MonsterInfo.InSight];
                        else if (Kernel.GamePool.ContainsKey(ThunderCloud.MonsterInfo.InSight))
                            insight = Kernel.GamePool[ThunderCloud.MonsterInfo.InSight].Player;
                        if (insight == null || insight.Dead || (insight.MonsterInfo != null && insight.MonsterInfo.Guard))
                        {
                            ThunderCloud.MonsterInfo.InSight = 0;
                            break;
                        }
                        new Game.Attacking.Handle(null, ThunderCloud, insight);
                        break;
                    }
                }
                else
                {
                    Entity insight = null;
                    if (Kernel.Maps[ThunderCloud.MapID].Entities.ContainsKey(ThunderCloud.MonsterInfo.InSight))
                        insight = Kernel.Maps[ThunderCloud.MapID].Entities[ThunderCloud.MonsterInfo.InSight];
                    else if (Kernel.GamePool.ContainsKey(ThunderCloud.MonsterInfo.InSight))
                        insight = Kernel.GamePool[ThunderCloud.MonsterInfo.InSight].Player;
                    if (insight == null || insight.Dead || (insight.MonsterInfo != null && insight.MonsterInfo.Guard))
                    {
                        ThunderCloud.MonsterInfo.InSight = 0;
                        return;
                    }
                    new Game.Attacking.Handle(null, ThunderCloud, insight);
                }
            }

        }
        private void CharactersCallback(GameState client, int time)
        {
            #region lacb
            if (client.Player.lacb >= 10 & client.Player.lacb <= 300)
            {//MenaMagice 
                client.Player.Update((byte)Update.mantos, 1, true);
            }
            if (client.Player.lacb >= 300 & client.Player.lacb <= 600)
            {
                client.Player.Update((byte)Update.mantos, 2, true);
            }
            if (client.Player.lacb >= 600 & client.Player.lacb <= 900)
            {
                client.Player.Update((byte)Update.mantos, 3, true);
            }
            if (client.Player.lacb >= 900 & client.Player.lacb <= 1300)
            {
                client.Player.Update((byte)Update.mantos, 4, true);
            }
            if (client.Player.lacb >= 1300 & client.Player.lacb <= 1600)
            {
                client.Player.Update((byte)Update.mantos, 5, true);
            }
            if (client.Player.lacb >= 1600 & client.Player.lacb <= 1900)
            {
                client.Player.Update((byte)Update.mantos, 6, true);
            }
            if (client.Player.lacb >= 1900 & client.Player.lacb <= 2200)
            {
                client.Player.Update((byte)Update.mantos, 7, true);
            }
            if (client.Player.lacb >= 2200 & client.Player.lacb <= 2800)
            {
                client.Player.Update((byte)Update.mantos, 8, true);
            }
            if (client.Player.lacb >= 2800 & client.Player.lacb <= 3400)
            {
                client.Player.Update((byte)Update.mantos, 9, true);
            }
            if (client.Player.lacb >= 3400 & client.Player.lacb <= 4200)
            {
                client.Player.Update((byte)Update.mantos, 10, true);
            }
            if (client.Player.lacb >= 4200 & client.Player.lacb <= 5400)
            {
                client.Player.Update((byte)Update.mantos, 11, true);
            }
            if (client.Player.lacb >= 5400 & client.Player.lacb <= 6800)
            {
                client.Player.Update((byte)Update.mantos, 12, true);
            }
            if (client.Player.lacb >= 6800)
            {
                client.Player.Update((byte)Update.mantos, 13, true);
            }
            #endregion  
            #region Activeness
            if (client.Activenes != null)
            {
                if (Time32.Now >= client.Activenes.HalfHourTask.AddMinutes(30))
                {
                    client.Activenes.HalfHourTask = Time32.Now;
                    client.Player.HoursTimes++;
                    client.Activenes.SendSinglePacket(client, Activeness.Types.HoursTask, (byte)(client.Player.HoursTimes));
                }
            }
            #endregion  
            if (!Valid(client)) return;
            Time32 Now32 = new Time32(time);
            
            if (client.Player.ContainsFlag3(Network.GamePackets.Update.Flags3.BackFire))
            {
                if (Time32.Now >= client.Player.BackFireStamp.AddSeconds(10))
                {
                    client.Player.RemoveFlag3(Network.GamePackets.Update.Flags3.BackFire);
                }
            }

            if (client.Player.ContainsFlag3(Network.GamePackets.Update.Flags3.WaniacDance))
            {
                if (Time32.Now >= client.Player.ManiacDanceStamp.AddSeconds(15))
                {
                    client.Player.RemoveFlag3(Network.GamePackets.Update.Flags3.WaniacDance);
                }
            }
            if (client.OnDonation)
            {
                if (DateTime.Now >= client.MatrixItem.AddHours(1.0))
                {
                    SafeDictionary<uint, Game.ConquerStructures.NobilityInformation> Board = new SafeDictionary<uint, Game.ConquerStructures.NobilityInformation>(10000);
                    client.NobilityInformation.Donation -= client.Donationx;
                    Board.Add(client.Player.UID, client.NobilityInformation);
                    Database.NobilityTable.UpdateNobilityInformation(client.NobilityInformation);
                    Game.ConquerStructures.Nobility.Sort(client.Player.UID);
                    client.OnDonation = false;
                }
            }

            //   #region EpicMonk
            //  if (client.Spells != null)
            //  {
            //   if (client.Spells.ContainsKey(12550) ||
            //      client.Spells.ContainsKey(12560) ||
            //       client.Spells.ContainsKey(12570))
            //   {
            //    if (!DataHolder.IsMonk(client.Entity.Class))
            //   {

            ////   client.RemoveSpell(client.Spells[12550]);
            //  client.RemoveSpell(client.Spells[12560]);
            //  client.RemoveSpell(client.Spells[12570]);
            //  }
            //  }
            //    }
            // #endregion

            #region WardrobeTitles
            if (Time32.Now >= client.Player.LastWardrobeStamp.AddMinutes(2)) { client.Player.LastWardrobeStamp = Time32.Now; new TitleStorage().CheckTitles(client); }
            #endregion
            if (client.Player.ContainsFlag3(Network.GamePackets.Update.Flags3.DivineGuard))
            {
                if (Time32.Now >= client.Player.DivineGuardStamp.AddSeconds(10))
                {
                    client.Player.RemoveFlag3(Network.GamePackets.Update.Flags3.DivineGuard);
                    client.LoadItemStats();
                }
            }
            if (client.Player.ContainsFlag3(Network.GamePackets.Update.Flags3.ShieldBreak))
            {
                if (Time32.Now >= client.Player.ShieldBreakStamp.AddSeconds(10))
                {
                    client.Player.RemoveFlag3(Network.GamePackets.Update.Flags3.ShieldBreak);
                    client.LoadItemStats();
                }
            }
            if (client.Player.ContainsFlag4(Update.Flags4.Omnipotence))
            {
                if (Time32.Now > client.Player.OmnipotenceStamp.AddSeconds(20))
                {
                    client.Player.RemoveFlag4(Update.Flags4.Omnipotence);
                }
            }
            if (client.Player.ContainsFlag4(Update.Flags4.xChillingSnow))
            {
                if (Time32.Now >= client.Player.ChillingSnowStamp.AddSeconds(client.Player.ChillingSnow))
                {
                    client.Player.RemoveFlag4(Update.Flags4.xChillingSnow);
                    client.Player.ChillingSnow = 0;
                }
            }
            if (client.Player.ContainsFlag4(Update.Flags4.xFreezingPelter))
            {
                if (Time32.Now >= client.Player.FreezingPelterStamp.AddSeconds(client.Player.FreezingPelter))
                {
                    client.Player.RemoveFlag4(Update.Flags4.xFreezingPelter);
                    client.Player.FreezingPelter = 0;
                }
            }
            if (client.Player.ContainsFlag4(Update.Flags4.HealingSnow))
            {
                if (Time32.Now > client.Player.HealingSnowStamp.AddSeconds(5))
                {
                    client.Player.HealingSnowStamp = Time32.Now;
                    var spell = Database.SpellTable.GetSpell(12950, client);
                    client.Player.Hitpoints += (uint)spell.FirstDamage;
                    if (client.Player.Hitpoints > client.Player.MaxHitpoints)
                        client.Player.Hitpoints = client.Player.MaxHitpoints;
                    client.Player.Mana += (ushort)spell.SecondDamage;
                    if (client.Player.Mana > client.Player.MaxMana)
                        client.Player.Mana = client.Player.MaxMana;
                }
            }
            if (client.Player.ContainsFlag4(Network.GamePackets.Update.Flags4.RevengeTaill))
            {
                if (Time32.Now >= client.Player.RevengeTaillStamp.AddSeconds(10))
                {
                    client.Player.RemoveFlag4(Network.GamePackets.Update.Flags4.RevengeTaill);
                }
            }
            if (client.Player.MapID == 2014)
            {
                if (DateTime.Now.Minute >= 19 && DateTime.Now.Minute >= 20)
                {
                    client.Player.Teleport(1002, 300, 278);
                }
            }
            if (client.Player.Titles.Count > 0)
            {
                foreach (var titles in client.Player.Titles)
                {
                    if (Now64 > titles.Value)
                    {
                        client.Player.RemoveTopStatus((UInt64)titles.Key);
                    }
                }
            }
            if ((client.Player.attributes9 == true) && (DateTime.Now > client.Player.attributestime9.AddSeconds(80.0)) && client.Player.StartTimer)
            {
                client.Player.MaxAttack -= 3000;
                client.Player.MinAttack -= 3000;
                client.Player.MaxHitpoints -= 3000;
                client.Player.Hitpoints -= 3000;
                client.Player.MagicAttack -= 3000;
                client.Player.attributes9 = false;
            }
            if ((client.Player.attributes8 == true) && (DateTime.Now > client.Player.attributestime8.AddSeconds(80.0)) && client.Player.StartTimer)
            {
                client.Player.attributes8 = false;
            }
            if ((client.Player.attributes7 == true) && (DateTime.Now > client.Player.attributestime7.AddSeconds(80.0)) && client.Player.StartTimer)
            {
                client.Player.Breaktrough -= 1500;
                client.Player.attributes7 = false;
            }
            if ((client.Player.attributes6 == true) && (DateTime.Now > client.Player.attributestime6.AddSeconds(80.0)) && client.Player.StartTimer)
            {
                client.Player.CriticalStrike -= 15000;
                client.Player.SkillCStrike -= 15000;
                client.Player.attributes6 = false;
            }
            if ((client.Player.attributes5 == true) && (DateTime.Now > client.Player.attributestime5.AddSeconds(80.0)) && client.Player.StartTimer)
            {
                client.Player.Counteraction -= 1500;
                client.Player.attributes5 = false;
            }
            if ((client.Player.attributes4 == true) && (DateTime.Now > client.Player.attributestime4.AddSeconds(80.0)) && client.Player.StartTimer)
            {
                client.Player.Immunity -= 15000;
                client.Player.attributes4 = false;
            }
            if ((client.Player.attributes3 == true) && (DateTime.Now > client.Player.attributestime3.AddSeconds(80.0)) && client.Player.StartTimer)
            {
                client.Player.PhysicalDamageIncrease -= 3000;
                client.Player.attributes3 = false;
            }
            if ((client.Player.attributes2 == true) && (DateTime.Now > client.Player.attributestime2.AddSeconds(80.0)) && client.Player.StartTimer)
            {
                client.Player.MagicDamageIncrease -= 3000;
                client.Player.attributes2 = false;
            }
            if ((client.Player.attributes1 == true) && (DateTime.Now > client.Player.attributestime1.AddSeconds(80.0)) && client.Player.StartTimer)
            {
                client.Player.PhysicalDamageDecrease -= 3000;
                client.Player.attributes1 = false;
            }
            if ((client.Player.attributes == true) && (DateTime.Now > client.Player.attributestime.AddSeconds(80.0)) && client.Player.StartTimer)
            {
                client.Player.MagicDamageDecrease -= 3000;
                client.Player.attributes = false;
            }
            #region GM Effect

            if (client.Account.State ==Database.AccountTable.AccountState.ProjectManager)
            {
                //client.Entity.Update(_String.Effect,"stipple_bdh",true);

               // client.Entity.Update(_String.Effect, "TSM_SXJ_HPhf", true);

              //  client.Entity.Update(_String.Effect, "goldendragon", true);

            }

            #endregion  
            #region Training points
            if (client.Player.HeavenBlessing > 0 && !client.Player.Dead)
            {
                if (Now32 > client.LastTrainingPointsUp.AddMinutes(10))
                {
                    client.OnlineTrainingPoints += 10;
                    if (client.OnlineTrainingPoints >= 30)
                    {
                        client.OnlineTrainingPoints -= 30;
                        client.IncreaseExperience(client.ExpBall / 100, false);
                    }
                    client.LastTrainingPointsUp = Now32;
                    client.Player.Update(Network.GamePackets.Update.OnlineTraining, client.OnlineTrainingPoints, false);
                }
            }
            #endregion          
            #region Minning
            if (client.Mining && !client.Player.Dead)
            {
                if (Now32 >= client.MiningStamp.AddSeconds(2))
                {
                    client.MiningStamp = Now32;
                    Game.ConquerStructures.Mining.Mine(client);
                }
            }
            #endregion
            #region OnlinePoints
                if (Time32.Now > client.Player.OnlinePointStamp.AddMinutes(1))
                {
                    client.Player.OnlinePoints += 1;
                    client.Player.OnlinePointStamp = Time32.Now;
                }
            #endregion  
            #region Twin  Effect
            if (client.Player.MapID == 1002)
            {
                if (Kernel.GetDistance(client.Player.X, client.Player.Y, 312, 279) < 17 && !client.Effect)
                {
                    client.Effect = true;
                    if (client.Player.MapID == 1002)
                    {
                        Network.GamePackets.FloorItem floorItem = new Network.GamePackets.FloorItem(true);
                        floorItem.ItemID = 1025;
                        floorItem.MapID = 1002;
                        floorItem.X = 312;
                        floorItem.Y = 279;
                        floorItem.Type = Network.GamePackets.FloorItem.Effect;
                        client.Send(floorItem);
                    }
                }
                else
                {
                    if (Kernel.GetDistance(client.Player.X, client.Player.Y, 312, 279) > 17)
                    {
                        client.Effect = false;
                    }
                }
            }
            #endregion        
            #region AutoSave
            if ((DateTime.Now.Second == 0) || DateTime.Now.Second == 5)
            {
                Program.CommandsAI("@save");
            }
            #endregion AutoSave
            #region MentorPrizeSave
            if (Now32 > client.LastMentorSave.AddSeconds(5))
            {
                
                Database.KnownPersons.SaveApprenticeInfo(client.AsApprentice);
                client.LastMentorSave = Now32;
            }
            #endregion
            #region Attackable
            if (client.JustLoggedOn)
            {
                client.JustLoggedOn = false;
                client.ReviveStamp = Now32;
            }
            if (!client.Attackable)
            {
                if (Now32 > client.ReviveStamp.AddSeconds(5))
                {
                    client.Attackable = true;
                }
            }
            #endregion
            #region DoubleExperience
            if (client.Player.DoubleExperienceTime == 0 && client.SuperPotion > 0)
            {
                client.SuperPotion = 0;
            }
            if (client.Player.DoubleExperienceTime > 0)
            {
                if (Now32 >= client.Player.DoubleExpStamp.AddMilliseconds(1000))
                {
                    client.Player.DoubleExpStamp = Now32;
                    client.Player.DoubleExperienceTime--;
                }
            }
            #endregion
            #region HeavenBlessing
            if (client.Player.HeavenBlessing > 0)
            {
                if (Now32 > client.Player.HeavenBlessingStamp.AddMilliseconds(1000))
                {
                    client.Player.HeavenBlessingStamp = Now32;
                    client.Player.HeavenBlessing--;
                }
            }
            #endregion
            #region Enlightment
            if (client.Player.EnlightmentTime > 0)
            {
                if (Now32 >= client.Player.EnlightmentStamp.AddMinutes(1))
                {
                    client.Player.EnlightmentStamp = Now32;
                    client.Player.EnlightmentTime--;
                    if (client.Player.EnlightmentTime % 10 == 0 && client.Player.EnlightmentTime > 0)
                        client.IncreaseExperience(Game.Attacking.Calculate.Percent((int)client.ExpBall, .10F), false);
                }
            }
            #endregion
            #region starTeam
            if (client.Team != null)
            {
                if (client.Player.MapID == client.Team.Lider.Player.MapID)
                {
                    Data Data = new Data(true);
                    Data.UID = client.Team.Lider.Player.UID;
                    Data.dwParam = client.Team.Lider.Player.MapID;
                    Data.ID = Data.TeamMemberPos;
                    Data.wParam1 = client.Team.Lider.Player.X;
                    Data.wParam2 = client.Team.Lider.Player.Y;
                    Data.Send(client);
                }
            }
            #endregion
            #region PKPoints
            if (Now32 >= client.Player.PKPointDecreaseStamp.AddMinutes(5))
            {
                client.Player.PKPointDecreaseStamp = Now32;
                if (client.Player.PKPoints > 0)
                {
                    client.Player.PKPoints--;
                }
                else
                    client.Player.PKPoints = 0;
            }
            #endregion
            #region OverHP
            if (client.Player.FullyLoaded)
            {
                if (client.Player.Hitpoints > client.Player.MaxHitpoints && client.Player.MaxHitpoints > 1 && !client.Player.Transformed)
                {
                    client.Player.Hitpoints = client.Player.MaxHitpoints;
                }
            }
            #endregion
            #region Die Delay
            if (client.Player.ContainsFlag((ulong)Update.Flags.Dead) && !client.Player.ContainsFlag((ulong)Update.Flags.Ghost))
            {
                if (Now32 > client.Player.DeathStamp.AddSeconds(0))
                {
                    #region StraightLife
                    Game.Enums.PerfectionEffect effect = Enums.PerfectionEffect.StraightLife;
                    byte chance = 0;
                    new MsgRefineEffect().GenerateChance(client.Player, Game.Enums.PerfectionEffect.StraightLife, ref chance);
                    if (Kernel.Rate(chance))
                    {
                        client.Player.BringToLife();
                        client.Attackable = true;
                        client.SendScreen(Kernel.FinalizeProtoBuf(new Network.GamePackets.MsgRefineEffect.MsgRefineEffectProto() { AttackedUID = client.Player.Killer != null ? client.Player.Killer.UID : 0, AttackerUID = client.Player.UID, Effect = (uint)effect }, 3254), true);
                    }
                    else
                    {
                    #endregion
                        client.Player.AddFlag((ulong)Update.Flags.Ghost);
                        if (client.Player.Body % 10 < 3)
                            client.Player.TransformationID = 99;
                        else client.Player.TransformationID = 98;
                        client.SendScreenSpawn(client.Player, true);
                        client.Player.SendSpawn(client, true);
                    }
                }
            }
            #endregion
            #region ChainBolt
            if (client.Player.ContainsFlag2(Update.Flags2.ChainBoltActive))
                if (Now32 > client.Player.ChainboltStamp.AddSeconds(client.Player.ChainboltTime))
                    client.Player.RemoveFlag2(Update.Flags2.ChainBoltActive);
            #endregion
            #region fLags
            if (client.Player.HasMagicDefender && Now32 >= client.Player.MagicDefenderStamp.AddSeconds(client.Player.MagicDefenderSecs))
            {
                client.Player.RemoveMagicDefender();
            }
            if (Now32 >= client.Player.BlackbeardsRageStamp.AddSeconds(60))
            {
                client.Player.RemoveFlag2(Mr_Panda.Network.GamePackets.Update.Flags2.BlackbeardsRage);
            }
            if (Now32 >= client.Player.CannonBarrageStamp.AddSeconds(60))
            {
                client.Player.RemoveFlag2(Mr_Panda.Network.GamePackets.Update.Flags2.CannonBarrage);
            }
            if (Now32 >= client.Player.FatigueStamp.AddSeconds(client.Player.FatigueSecs))
            {
                client.Player.RemoveFlag2(Mr_Panda.Network.GamePackets.Update.Flags2.Fatigue);
                client.Player.IsDefensiveStance = false;
            }
            if (Now32 > client.Player.GuildRequest.AddSeconds(30))
            {
                client.GuildJoinTarget = 0;
            }
            #endregion
            #region Weekly PK
            if (Now64.Hour == 20 && Now64.Minute == 00 && Now64.Second == 10)
            {
                client.MessageBox("Weekly PK has begun! Would you like to join?",
                      (p) => { p.Player.Teleport(1002, 327, 194); }, null, 20);
            }
            #endregion
            #region mystryland start
            if (Now64.Minute == 1 && Now64.Second == 1)
            {
                client.MessageBox("MystryLand has begun! Would you like to join?",
                      (p) => { p.Player.Teleport(1002, 313, 262); }, null, 20);
            }
            #endregion
            #region mysterylandover
            if (Now64.Minute == 15 && Now64.Second == 0 && (client.Player.MapID == 4000))
            {
               
                                                    client.Player.Teleport(1002, 300, 278);
                                                    client.Send(new NpcReply(NpcReply.MessageBox, "Sorry Player MysteryLand is Over come again next hour ;) "));
                                                }
												
            #endregion
            #region Monthly PK
            if (Now64.Hour == 21 && Now64.Minute == 00 && Now64.Second == 30)
            {
                client.MessageBox("MonthlyPK has begun! Would you like to join?",
                  (p) => { p.Player.Teleport(1002, 316, 149); }, null, 20);
                Kernel.SendWorldMessage(new Message("MonthelyPk has ben started", Color.Red, Message.Center));
            }
            if (Now64.Hour == 21 && Now64.Minute == 15)
            {
                Kernel.SendWorldMessage(new Message("MonthelyPk Ended, Go to clam your reward now!", Color.Red, Message.Center));
            }
            #endregion
            #region The-Monster
            #region BigMonster [War]
            #region LostMan
            if (DateTime.Now.Hour == 12 && DateTime.Now.Minute == 10 && DateTime.Now.Second == 05)
            {
                ushort x = 0, y = 0;
                ushort MapID = 1038;
                y = 132;
                x = 120;
                if (Database.DMaps.LoadMap(MapID))
                {
                    if (Program.LostMan)
                    {
                        if (Kernel.Maps.ContainsKey(MapID))
                        {
                            var Map = Kernel.Maps[MapID];
                            if (Database.MonsterInformation.MonsterInformations.ContainsKey(417101))
                            {
                                Database.MonsterInformation mt = Database.MonsterInformation.MonsterInformations[417101];
                                mt.BoundX = x;
                                Program.LostMan = false;
                                mt.BoundY = y;
                                Entity entity = new Entity(EntityFlag.Monster, false);
                                entity.MapObjType = MapObjectType.Monster;
                                entity.MonsterInfo = mt.Copy();
                                entity.MonsterInfo.Owner = entity;
                                entity.Name = mt.Name;
                                entity.MinAttack = mt.MinAttack;
                                entity.MaxAttack = entity.MagicAttack = mt.MaxAttack;
                                entity.Hitpoints = entity.MaxHitpoints = mt.Hitpoints;
                                entity.Defence = mt.Defence;
                                entity.Body = mt.Mesh;
                                entity.Level = mt.Level;
                                entity.UID = Map.EntityUIDCounter.Next;
                                entity.MapID = MapID;
                                entity.X = x;
                                entity.Boss = 1;
                                entity.Y = y;
                                if (x == 0 || y == 0)
                                {
                                    var cord = Map.RandomCoordinates();
                                    entity.X = cord.Item1;
                                    entity.Y = cord.Item2;
                                    do
                                    {
                                        cord = Map.RandomCoordinates();
                                        entity.X = cord.Item1;
                                        entity.Y = cord.Item2;
                                    }
                                    while (!Map.Floor[entity.X, entity.Y, MapObjectType.Monster]);
                                }

                                Map.AddEntity(entity);
                                Network.GamePackets._String stringPacket =
                new Network.GamePackets._String(true);
                                stringPacket.UID = entity.UID;
                                stringPacket.Type = Network.GamePackets._String.Effect;
                                stringPacket.Texts.Add("MBStandard");
                                Data data = new Data(true);
                                data.UID = entity.UID;
                                data.ID = Network.GamePackets.Data.AddEntity;
                                data.wParam1 = entity.X;
                                data.wParam2 = entity.Y;
                                foreach (Client.GameState clllient in Program.Values)
                                {
                                    if (clllient.Map.ID == entity.MapID)
                                    {
                                        if (Kernel.GetDistance(clllient.Player.X, clllient.Player.Y, entity.X, entity.Y) <
                                            Constants.nScreenDistance)
                                        {
                                            entity.SendSpawn(clllient, false);
                                            clllient.Send(stringPacket);
                                            clllient.Send(data);
                                            if (entity.MaxHitpoints > 65535)
                                            {
                                                Update upd = new Update(true) { UID = entity.UID };
                                                upd.Append(Update.MaxHitpoints, entity.MaxHitpoints);
                                                upd.Append(Update.Hitpoints, entity.Hitpoints);
                                                clllient.Send(upd);
                                            }

                                        }
                                    }
                                }
                                foreach (var client10 in Program.Values)
                                {
                                    client10.Player.SendSysMessage("LostMan W7sh al Chi[400] Low 3ez Tro7 Dos Ok!");
                                    client10.MessageBox("LostMan W7sh al Chi[400] Low 3ez Tro7 Dos Ok?",
                                   (p) => { p.Player.Teleport(39981, 55, 55); }, null, 20);
                                }
                            }
                        }
                    }
                }
            }
            #endregion
            #region Legendarywarrior
            if (DateTime.Now.Hour == 00 && DateTime.Now.Minute == 10 && DateTime.Now.Second == 05)
            {
                ushort x = 0, y = 0;
                ushort MapID = 1038;
                y = 132;
                x = 120;
                uint id = 417110;
                string name = "Legendarywarrior";
                if (Database.DMaps.LoadMap(MapID))
                {
                    if (Program.Legendary)
                    {
                        if (Kernel.Maps.ContainsKey(MapID))
                        {
                            var Map = Kernel.Maps[MapID];
                            if (Database.MonsterInformation.MonsterInformations.ContainsKey(id))
                            {
                                Database.MonsterInformation mt = Database.MonsterInformation.MonsterInformations[id];
                                mt.BoundX = x;
                                Program.Legendary = false;
                                mt.BoundY = y;
                                Entity entity = new Entity(EntityFlag.Monster, false);
                                entity.MapObjType = MapObjectType.Monster;
                                entity.MonsterInfo = mt.Copy();
                                entity.MonsterInfo.Owner = entity;
                                entity.Name = mt.Name;
                                entity.MinAttack = mt.MinAttack;
                                entity.MaxAttack = entity.MagicAttack = mt.MaxAttack;
                                entity.Hitpoints = entity.MaxHitpoints = mt.Hitpoints;
                                entity.Defence = mt.Defence;
                                entity.Body = mt.Mesh;
                                entity.Level = mt.Level;
                                entity.UID = Map.EntityUIDCounter.Next;
                                entity.MapID = MapID;
                                entity.X = x;
                                entity.Boss = 1;
                                entity.Y = y;
                                if (x == 0 || y == 0)
                                {
                                    var cord = Map.RandomCoordinates();
                                    entity.X = cord.Item1;
                                    entity.Y = cord.Item2;
                                    do
                                    {
                                        cord = Map.RandomCoordinates();
                                        entity.X = cord.Item1;
                                        entity.Y = cord.Item2;
                                    }
                                    while (!Map.Floor[entity.X, entity.Y, MapObjectType.Monster]);
                                }

                                Map.AddEntity(entity);
                                Network.GamePackets._String stringPacket =
                new Network.GamePackets._String(true);
                                stringPacket.UID = entity.UID;
                                stringPacket.Type = Network.GamePackets._String.Effect;
                                stringPacket.Texts.Add("MBStandard");
                                Data data = new Data(true);
                                data.UID = entity.UID;
                                data.ID = Network.GamePackets.Data.AddEntity;
                                data.wParam1 = entity.X;
                                data.wParam2 = entity.Y;
                                foreach (Client.GameState clllient in Program.Values)
                                {
                                    if (clllient.Map.ID == entity.MapID)
                                    {
                                        if (Kernel.GetDistance(clllient.Player.X, clllient.Player.Y, entity.X, entity.Y) <
                                            Constants.nScreenDistance)
                                        {
                                            entity.SendSpawn(clllient, false);
                                            clllient.Send(stringPacket);
                                            clllient.Send(data);
                                            if (entity.MaxHitpoints > 65535)
                                            {
                                                Update upd = new Update(true) { UID = entity.UID };
                                                upd.Append(Update.MaxHitpoints, entity.MaxHitpoints);
                                                upd.Append(Update.Hitpoints, entity.Hitpoints);
                                                clllient.Send(upd);
                                            }

                                        }
                                    }
                                }
                                foreach (var client10 in Program.Values)
                                {
                                    client10.Player.SendSysMessage(name + " W7sh al Jiang[Epic] low Htro7 Dos Ok!");
                                    client10.MessageBox(name + " W7sh al Jiang[Epic] low Htro7 Dos Ok?",
                                   (p) => { p.Player.Teleport(MapID, x, y); }, null, 20);
                                }
                            }
                        }
                    }
                }
            }
            #endregion
            #endregion
            #region BigMonster [SavageBone]
            #region ThrillingSpook
            if (DateTime.Now.Minute == 45 && DateTime.Now.Second == 10)
            {
                ushort x = 0, y = 0;
                ushort MapID = 39984;
                y = 290;
                x = 152;
                uint id = 4172;
                string name = "ThrillingSpook";
                if (Database.DMaps.LoadMap(MapID))
                {
                    if (Program.ThrillingSpook)
                    {
                        if (Kernel.Maps.ContainsKey(MapID))
                        {
                            var Map = Kernel.Maps[MapID];
                            if (Database.MonsterInformation.MonsterInformations.ContainsKey(id))
                            {
                                Database.MonsterInformation mt = Database.MonsterInformation.MonsterInformations[id];
                                mt.BoundX = x;
                                Program.ThrillingSpook = false;
                                mt.BoundY = y;
                                Entity entity = new Entity(EntityFlag.Monster, false);
                                entity.MapObjType = MapObjectType.Monster;
                                entity.MonsterInfo = mt.Copy();
                                entity.MonsterInfo.Owner = entity;
                                entity.Name = mt.Name;
                                entity.MinAttack = mt.MinAttack;
                                entity.MaxAttack = entity.MagicAttack = mt.MaxAttack;
                                entity.Hitpoints = entity.MaxHitpoints = mt.Hitpoints;
                                entity.Defence = mt.Defence;
                                entity.Body = mt.Mesh;
                                entity.Level = mt.Level;
                                entity.UID = Map.EntityUIDCounter.Next;
                                entity.MapID = MapID;
                                entity.X = x;
                                entity.Boss = 1;
                                entity.Y = y;
                                if (x == 0 || y == 0)
                                {
                                    var cord = Map.RandomCoordinates();
                                    entity.X = cord.Item1;
                                    entity.Y = cord.Item2;
                                    do
                                    {
                                        cord = Map.RandomCoordinates();
                                        entity.X = cord.Item1;
                                        entity.Y = cord.Item2;
                                    }
                                    while (!Map.Floor[entity.X, entity.Y, MapObjectType.Monster]);
                                }

                                Map.AddEntity(entity);
                                Network.GamePackets._String stringPacket =
                                new Network.GamePackets._String(true);
                                stringPacket.UID = entity.UID;
                                stringPacket.Type = Network.GamePackets._String.Effect;
                                stringPacket.Texts.Add("MBStandard");
                                Data data = new Data(true);
                                data.UID = entity.UID;
                                data.ID = Network.GamePackets.Data.AddEntity;
                                data.wParam1 = entity.X;
                                data.wParam2 = entity.Y;
                                foreach (Client.GameState clllient in Program.Values)
                                {
                                    if (clllient.Map.ID == entity.MapID)
                                    {
                                        if (Kernel.GetDistance(clllient.Player.X, clllient.Player.Y, entity.X, entity.Y) <
                                            Constants.nScreenDistance)
                                        {
                                            entity.SendSpawn(clllient, false);
                                            clllient.Send(stringPacket);
                                            clllient.Send(data);
                                            if (entity.MaxHitpoints > 65535)
                                            {
                                                Update upd = new Update(true) { UID = entity.UID };
                                                upd.Append(Update.MaxHitpoints, entity.MaxHitpoints);
                                                upd.Append(Update.Hitpoints, entity.Hitpoints);
                                                clllient.Send(upd);
                                            }

                                        }
                                    }
                                }
                                foreach (var client10 in Program.Values)
                                {
                                    client10.Player.SendSysMessage(name + " has appeared.  Hurry and go defeat the beast!");
                                    client10.MessageBox(name + " has appeared Would you Want to Kill-Monster?",
                                   (p) => { p.Player.Teleport(MapID, x, y); }, null, 20);
                                }
                            }
                        }
                    }
                }
            }
            #endregion
            #region SnowBanshee
            //if (DateTime.Now.Minute == 30 && DateTime.Now.Second == 10)
            //{
            //    ushort x = 0, y = 0;
            //    ushort MapID = 39984;
            //    y = 226;
            //    x = 360;
            //    uint id = 4171;
            //    string name = "SnowBanshee";
            //    if (Database.DMaps.LoadMap(MapID))
            //    {
            //        if (Program.SnowBa)
            //        {
            //            if (Kernel.Maps.ContainsKey(MapID))
            //            {
            //                var Map = Kernel.Maps[MapID];
            //                if (Database.MonsterInformation.MonsterInformations.ContainsKey(id))
            //                {
            //                    Database.MonsterInformation mt = Database.MonsterInformation.MonsterInformations[id];
            //                    mt.BoundX = x;
            //                    Program.SnowBa = false;
            //                    mt.BoundY = y;
            //                    Entity entity = new Entity(EntityFlag.Monster, false);
            //                    entity.MapObjType = MapObjectType.Monster;
            //                    entity.MonsterInfo = mt.Copy();
            //                    entity.MonsterInfo.Owner = entity;
            //                    entity.Name = mt.Name;
            //                    entity.MinAttack = mt.MinAttack;
            //                    entity.MaxAttack = entity.MagicAttack = mt.MaxAttack;
            //                    entity.Hitpoints = entity.MaxHitpoints = mt.Hitpoints;
            //                    entity.Defence = mt.Defence;
            //                    entity.Body = mt.Mesh;
            //                    entity.Level = mt.Level;
            //                    entity.UID = Map.EntityUIDCounter.Next;
            //                    entity.MapID = MapID;
            //                    entity.X = x;
            //                    entity.Boss = 1;
            //                    entity.Y = y;
            //                    if (x == 0 || y == 0)
            //                    {
            //                        var cord = Map.RandomCoordinates();
            //                        entity.X = cord.Item1;
            //                        entity.Y = cord.Item2;
            //                        do
            //                        {
            //                            cord = Map.RandomCoordinates();
            //                            entity.X = cord.Item1;
            //                            entity.Y = cord.Item2;
            //                        }
            //                        while (!Map.Floor[entity.X, entity.Y, MapObjectType.Monster]);
            //                    }

            //                    Map.AddEntity(entity);
            //                    Network.GamePackets._String stringPacket =
            //                    new Network.GamePackets._String(true);
            //                    stringPacket.UID = entity.UID;
            //                    stringPacket.Type = Network.GamePackets._String.Effect;
            //                    stringPacket.Texts.Add("MBStandard");
            //                    Data data = new Data(true);
            //                    data.UID = entity.UID;
            //                    data.ID = Network.GamePackets.Data.AddEntity;
            //                    data.wParam1 = entity.X;
            //                    data.wParam2 = entity.Y;
            //                    foreach (Client.GameState clllient in Program.Values)
            //                    {
            //                        if (clllient.Map.ID == entity.MapID)
            //                        {
            //                            if (Kernel.GetDistance(clllient.Player.X, clllient.Player.Y, entity.X, entity.Y) <
            //                                Constants.nScreenDistance)
            //                            {
            //                                entity.SendSpawn(clllient, false);
            //                                clllient.Send(stringPacket);
            //                                clllient.Send(data);
            //                                if (entity.MaxHitpoints > 65535)
            //                                {
            //                                    Update upd = new Update(true) { UID = entity.UID };
            //                                    upd.Append(Update.MaxHitpoints, entity.MaxHitpoints);
            //                                    upd.Append(Update.Hitpoints, entity.Hitpoints);
            //                                    clllient.Send(upd);
            //                                }

            //                            }
            //                        }
            //                    }
            //                    foreach (var client10 in Program.Values)
            //                    {
            //                        client10.Player.SendSysMessage(name + " has appeared.  Hurry and go defeat the beast!");
            //                        client10.MessageBox(name + " has appeared Would you Want to Kill-Monster?",
            //                       (p) => { p.Player.Teleport(MapID, x, y); }, null, 20);
            //                    }
            //                }
            //            }
            //        }
            //    }
            //}
            #endregion
            #region NemesisTyrant
            if (DateTime.Now.Minute == 15 && DateTime.Now.Second == 10)
            {
                ushort x = 0, y = 0;
                ushort MapID = 39984;
                y = 183;
                x = 132;
                uint id = 4220;
                string name = "NemesisTyrant";
                if (Database.DMaps.LoadMap(MapID))
                {
                    if (Program.Nemesis)
                    {
                        if (Kernel.Maps.ContainsKey(MapID))
                        {
                            var Map = Kernel.Maps[MapID];
                            if (Database.MonsterInformation.MonsterInformations.ContainsKey(id))
                            {
                                Database.MonsterInformation mt = Database.MonsterInformation.MonsterInformations[id];
                                mt.BoundX = x;
                                Program.Nemesis = false;
                                mt.BoundY = y;
                                Entity entity = new Entity(EntityFlag.Monster, false);
                                entity.MapObjType = MapObjectType.Monster;
                                entity.MonsterInfo = mt.Copy();
                                entity.MonsterInfo.Owner = entity;
                                entity.Name = mt.Name;
                                entity.MinAttack = mt.MinAttack;
                                entity.MaxAttack = entity.MagicAttack = mt.MaxAttack;
                                entity.Hitpoints = entity.MaxHitpoints = mt.Hitpoints;
                                entity.Defence = mt.Defence;
                                entity.Body = mt.Mesh;
                                entity.Level = mt.Level;
                                entity.UID = Map.EntityUIDCounter.Next;
                                entity.MapID = MapID;
                                entity.X = x;
                                entity.Boss = 1;
                                entity.Y = y;
                                if (x == 0 || y == 0)
                                {
                                    var cord = Map.RandomCoordinates();
                                    entity.X = cord.Item1;
                                    entity.Y = cord.Item2;
                                    do
                                    {
                                        cord = Map.RandomCoordinates();
                                        entity.X = cord.Item1;
                                        entity.Y = cord.Item2;
                                    }
                                    while (!Map.Floor[entity.X, entity.Y, MapObjectType.Monster]);
                                }

                                Map.AddEntity(entity);
                                Network.GamePackets._String stringPacket =
                                new Network.GamePackets._String(true);
                                stringPacket.UID = entity.UID;
                                stringPacket.Type = Network.GamePackets._String.Effect;
                                stringPacket.Texts.Add("MBStandard");
                                Data data = new Data(true);
                                data.UID = entity.UID;
                                data.ID = Network.GamePackets.Data.AddEntity;
                                data.wParam1 = entity.X;
                                data.wParam2 = entity.Y;
                                foreach (Client.GameState clllient in Program.Values)
                                {
                                    if (clllient.Map.ID == entity.MapID)
                                    {
                                        if (Kernel.GetDistance(clllient.Player.X, clllient.Player.Y, entity.X, entity.Y) <
                                            Constants.nScreenDistance)
                                        {
                                            entity.SendSpawn(clllient, false);
                                            clllient.Send(stringPacket);
                                            clllient.Send(data);
                                            if (entity.MaxHitpoints > 65535)
                                            {
                                                Update upd = new Update(true) { UID = entity.UID };
                                                upd.Append(Update.MaxHitpoints, entity.MaxHitpoints);
                                                upd.Append(Update.Hitpoints, entity.Hitpoints);
                                                clllient.Send(upd);
                                            }

                                        }
                                    }
                                }
                                foreach (var client10 in Program.Values)
                                {
                                    client10.Player.SendSysMessage(name + " has appeared.  Hurry and go defeat the beast!");
                                    client10.MessageBox(name + " has appeared Would you Want to Kill-Monster?",
                                   (p) => { p.Player.Teleport(MapID, x, y); }, null, 20);
                                }
                            }
                        }
                    }
                }
            }
            #endregion
            #region TeratoDragon
            if ((DateTime.Now.Minute == 00 && DateTime.Now.Second == 10))
            {
                ushort x = 0, y = 0;
                ushort MapID = 39984;
                y = 93;
                x = 212;
                uint id = 4152;
                string name = "TeratoDragon"; ;
                if (Database.DMaps.LoadMap(MapID))
                {
                    if (Program.TeratoDragon)
                    {
                        if (Kernel.Maps.ContainsKey(MapID))
                        {
                            var Map = Kernel.Maps[MapID];
                            if (Database.MonsterInformation.MonsterInformations.ContainsKey(id))
                            {
                                Database.MonsterInformation mt = Database.MonsterInformation.MonsterInformations[id];
                                mt.BoundX = x;
                                Program.TeratoDragon = false;
                                mt.BoundY = y;
                                Entity entity = new Entity(EntityFlag.Monster, false);
                                entity.MapObjType = MapObjectType.Monster;
                                entity.MonsterInfo = mt.Copy();
                                entity.MonsterInfo.Owner = entity;
                                entity.Name = mt.Name;
                                entity.MinAttack = mt.MinAttack;
                                entity.MaxAttack = entity.MagicAttack = mt.MaxAttack;
                                entity.Hitpoints = entity.MaxHitpoints = mt.Hitpoints;
                                entity.Defence = mt.Defence;
                                entity.Body = mt.Mesh;
                                entity.Level = mt.Level;
                                entity.UID = Map.EntityUIDCounter.Next;
                                entity.MapID = MapID;
                                entity.X = x;
                                entity.Boss = 1;
                                entity.Y = y;
                                if (x == 0 || y == 0)
                                {
                                    var cord = Map.RandomCoordinates();
                                    entity.X = cord.Item1;
                                    entity.Y = cord.Item2;
                                    do
                                    {
                                        cord = Map.RandomCoordinates();
                                        entity.X = cord.Item1;
                                        entity.Y = cord.Item2;
                                    }
                                    while (!Map.Floor[entity.X, entity.Y, MapObjectType.Monster]);
                                }

                                Map.AddEntity(entity);
                                Network.GamePackets._String stringPacket =
                                new Network.GamePackets._String(true);
                                stringPacket.UID = entity.UID;
                                stringPacket.Type = Network.GamePackets._String.Effect;
                                stringPacket.Texts.Add("MBStandard");
                                Data data = new Data(true);
                                data.UID = entity.UID;
                                data.ID = Network.GamePackets.Data.AddEntity;
                                data.wParam1 = entity.X;
                                data.wParam2 = entity.Y;
                                foreach (Client.GameState clllient in Program.Values)
                                {
                                    if (clllient.Map.ID == entity.MapID)
                                    {
                                        if (Kernel.GetDistance(clllient.Player.X, clllient.Player.Y, entity.X, entity.Y) <
                                            Constants.nScreenDistance)
                                        {
                                            entity.SendSpawn(clllient, false);
                                            clllient.Send(stringPacket);
                                            clllient.Send(data);
                                            if (entity.MaxHitpoints > 65535)
                                            {
                                                Update upd = new Update(true) { UID = entity.UID };
                                                upd.Append(Update.MaxHitpoints, entity.MaxHitpoints);
                                                upd.Append(Update.Hitpoints, entity.Hitpoints);
                                                clllient.Send(upd);
                                            }

                                        }
                                    }
                                }
                                foreach (var client10 in Program.Values)
                                {
                                    client10.Player.SendSysMessage(name + " has appeared.  Hurry and go defeat the beast!");
                                    client10.MessageBox(name + " has appeared Would you Want to Kill-Monster?",
                                   (p) => { p.Player.Teleport(MapID, x, y); }, null, 20);
                                }
                            }
                        }
                    }
                }
            }
            #endregion
            #endregion
            #region BigMonster [Stone]
            #region Shanghi
            if ((DateTime.Now.Minute == 09 && DateTime.Now.Second == 10))
            {
                ushort x = 0, y = 0;
                ushort MapID = 39990;
                y = 177;
                x = 114;
                uint id = 417109;
                string name = "Shanghi";
                if (Database.DMaps.LoadMap(MapID))
                {
                    if (Program.Shangi)
                    {
                        if (Kernel.Maps.ContainsKey(MapID))
                        {
                            var Map = Kernel.Maps[MapID];
                            if (Database.MonsterInformation.MonsterInformations.ContainsKey(id))
                            {
                                Database.MonsterInformation mt = Database.MonsterInformation.MonsterInformations[id];
                                mt.BoundX = x;
                                Program.Shangi = false;
                                mt.BoundY = y;
                                Entity entity = new Entity(EntityFlag.Monster, false);
                                entity.MapObjType = MapObjectType.Monster;
                                entity.MonsterInfo = mt.Copy();
                                entity.MonsterInfo.Owner = entity;
                                entity.Name = mt.Name;
                                entity.MinAttack = mt.MinAttack;
                                entity.MaxAttack = entity.MagicAttack = mt.MaxAttack;
                                entity.Hitpoints = entity.MaxHitpoints = mt.Hitpoints;
                                entity.Defence = mt.Defence;
                                entity.Body = mt.Mesh;
                                entity.Level = mt.Level;
                                entity.UID = Map.EntityUIDCounter.Next;
                                entity.MapID = MapID;
                                entity.X = x;
                                entity.Boss = 1;
                                entity.Y = y;
                                if (x == 0 || y == 0)
                                {
                                    var cord = Map.RandomCoordinates();
                                    entity.X = cord.Item1;
                                    entity.Y = cord.Item2;
                                    do
                                    {
                                        cord = Map.RandomCoordinates();
                                        entity.X = cord.Item1;
                                        entity.Y = cord.Item2;
                                    }
                                    while (!Map.Floor[entity.X, entity.Y, MapObjectType.Monster]);
                                }

                                Map.AddEntity(entity);
                                Network.GamePackets._String stringPacket =
                new Network.GamePackets._String(true);
                                stringPacket.UID = entity.UID;
                                stringPacket.Type = Network.GamePackets._String.Effect;
                                stringPacket.Texts.Add("MBStandard");
                                Data data = new Data(true);
                                data.UID = entity.UID;
                                data.ID = Network.GamePackets.Data.AddEntity;
                                data.wParam1 = entity.X;
                                data.wParam2 = entity.Y;
                                foreach (Client.GameState clllient in Program.Values)
                                {
                                    if (clllient.Map.ID == entity.MapID)
                                    {
                                        if (Kernel.GetDistance(clllient.Player.X, clllient.Player.Y, entity.X, entity.Y) <
                                            Constants.nScreenDistance)
                                        {
                                            entity.SendSpawn(clllient, false);
                                            clllient.Send(stringPacket);
                                            clllient.Send(data);
                                            if (entity.MaxHitpoints > 65535)
                                            {
                                                Update upd = new Update(true) { UID = entity.UID };
                                                upd.Append(Update.MaxHitpoints, entity.MaxHitpoints);
                                                upd.Append(Update.Hitpoints, entity.Hitpoints);
                                                clllient.Send(upd);
                                            }

                                        }
                                    }
                                }
                                foreach (var client10 in Program.Values)
                                {
                                    client10.Player.SendSysMessage(name + " has appeared.  Hurry and go defeat the beast!");
                                    client10.MessageBox(name + " has appeared Would you Want to Kill-Monster?",
                                   (p) => { p.Player.Teleport(MapID, x, y); }, null, 20);
                                }
                            }
                        }
                    }
                }
            }
            #endregion
            //#region Destructive
            //if ((DateTime.Now.Minute == 18 && DateTime.Now.Second == 10))
            //{
            //    ushort x = 0, y = 0;
            //    ushort MapID = 39990;
            //    y = 266;
            //    x = 159;
            //    uint id = 417107;
            //    string name = "destructive";
            //    if (Database.DMaps.LoadMap(MapID))
            //    {
            //        if (Program.Destructive)
            //        {
            //            if (Kernel.Maps.ContainsKey(MapID))
            //            {
            //                var Map = Kernel.Maps[MapID];
            //                if (Database.MonsterInformation.MonsterInformations.ContainsKey(id))
            //                {
            //                    Database.MonsterInformation mt = Database.MonsterInformation.MonsterInformations[id];
            //                    mt.BoundX = x;
            //                    Program.Destructive = false;
            //                    mt.BoundY = y;
            //                    Entity entity = new Entity(EntityFlag.Monster, false);
            //                    entity.MapObjType = MapObjectType.Monster;
            //                    entity.MonsterInfo = mt.Copy();
            //                    entity.MonsterInfo.Owner = entity;
            //                    entity.Name = mt.Name;
            //                    entity.MinAttack = mt.MinAttack;
            //                    entity.MaxAttack = entity.MagicAttack = mt.MaxAttack;
            //                    entity.Hitpoints = entity.MaxHitpoints = mt.Hitpoints;
            //                    entity.Defence = mt.Defence;
            //                    entity.Body = mt.Mesh;
            //                    entity.Level = mt.Level;
            //                    entity.UID = Map.EntityUIDCounter.Next;
            //                    entity.MapID = MapID;
            //                    entity.X = x;
            //                    entity.Boss = 1;
            //                    entity.Y = y;
            //                    if (x == 0 || y == 0)
            //                    {
            //                        var cord = Map.RandomCoordinates();
            //                        entity.X = cord.Item1;
            //                        entity.Y = cord.Item2;
            //                        do
            //                        {
            //                            cord = Map.RandomCoordinates();
            //                            entity.X = cord.Item1;
            //                            entity.Y = cord.Item2;
            //                        }
            //                        while (!Map.Floor[entity.X, entity.Y, MapObjectType.Monster]);
            //                    }

            //                    Map.AddEntity(entity);
            //                    Network.GamePackets._String stringPacket =
            //    new Network.GamePackets._String(true);
            //                    stringPacket.UID = entity.UID;
            //                    stringPacket.Type = Network.GamePackets._String.Effect;
            //                    stringPacket.Texts.Add("MBStandard");
            //                    Data data = new Data(true);
            //                    data.UID = entity.UID;
            //                    data.ID = Network.GamePackets.Data.AddEntity;
            //                    data.wParam1 = entity.X;
            //                    data.wParam2 = entity.Y;
            //                    foreach (Client.GameState clllient in Program.Values)
            //                    {
            //                        if (clllient.Map.ID == entity.MapID)
            //                        {
            //                            if (Kernel.GetDistance(clllient.Player.X, clllient.Player.Y, entity.X, entity.Y) <
            //                                Constants.nScreenDistance)
            //                            {
            //                                entity.SendSpawn(clllient, false);
            //                                clllient.Send(stringPacket);
            //                                clllient.Send(data);
            //                                if (entity.MaxHitpoints > 65535)
            //                                {
            //                                    Update upd = new Update(true) { UID = entity.UID };
            //                                    upd.Append(Update.MaxHitpoints, entity.MaxHitpoints);
            //                                    upd.Append(Update.Hitpoints, entity.Hitpoints);
            //                                    clllient.Send(upd);
            //                                }

            //                            }
            //                        }
            //                    }
            //                    foreach (var client10 in Program.Values)
            //                    {
            //                        client10.Player.SendSysMessage(name + " has appeared.  Hurry and go defeat the beast!");
            //                        client10.MessageBox(name + " has appeared Would you Want to Kill-Monster?",
            //                       (p) => { p.Player.Teleport(MapID, x, y); }, null, 20);
            //                    }
            //                }
            //            }
            //        }
            //    }
            //}
            //#endregion
            #region DeadLady
            if ((DateTime.Now.Minute == 27 && DateTime.Now.Second == 10))
            {
                ushort x = 0, y = 0;
                ushort MapID = 39990;
                y = 345;
                x = 289;
                uint id = 417103;
                string name = "DeadLady";
                if (Database.DMaps.LoadMap(MapID))
                {
                    if (Program.DeadLady)
                    {
                        if (Kernel.Maps.ContainsKey(MapID))
                        {
                            var Map = Kernel.Maps[MapID];
                            if (Database.MonsterInformation.MonsterInformations.ContainsKey(id))
                            {
                                Database.MonsterInformation mt = Database.MonsterInformation.MonsterInformations[id];
                                mt.BoundX = x;
                                Program.DeadLady = false;
                                mt.BoundY = y;
                                Entity entity = new Entity(EntityFlag.Monster, false);
                                entity.MapObjType = MapObjectType.Monster;
                                entity.MonsterInfo = mt.Copy();
                                entity.MonsterInfo.Owner = entity;
                                entity.Name = mt.Name;
                                entity.MinAttack = mt.MinAttack;
                                entity.MaxAttack = entity.MagicAttack = mt.MaxAttack;
                                entity.Hitpoints = entity.MaxHitpoints = mt.Hitpoints;
                                entity.Defence = mt.Defence;
                                entity.Body = mt.Mesh;
                                entity.Level = mt.Level;
                                entity.UID = Map.EntityUIDCounter.Next;
                                entity.MapID = MapID;
                                entity.X = x;
                                entity.Boss = 1;
                                entity.Y = y;
                                if (x == 0 || y == 0)
                                {
                                    var cord = Map.RandomCoordinates();
                                    entity.X = cord.Item1;
                                    entity.Y = cord.Item2;
                                    do
                                    {
                                        cord = Map.RandomCoordinates();
                                        entity.X = cord.Item1;
                                        entity.Y = cord.Item2;
                                    }
                                    while (!Map.Floor[entity.X, entity.Y, MapObjectType.Monster]);
                                }

                                Map.AddEntity(entity);
                                Network.GamePackets._String stringPacket =
                new Network.GamePackets._String(true);
                                stringPacket.UID = entity.UID;
                                stringPacket.Type = Network.GamePackets._String.Effect;
                                stringPacket.Texts.Add("MBStandard");
                                Data data = new Data(true);
                                data.UID = entity.UID;
                                data.ID = Network.GamePackets.Data.AddEntity;
                                data.wParam1 = entity.X;
                                data.wParam2 = entity.Y;
                                foreach (Client.GameState clllient in Program.Values)
                                {
                                    if (clllient.Map.ID == entity.MapID)
                                    {
                                        if (Kernel.GetDistance(clllient.Player.X, clllient.Player.Y, entity.X, entity.Y) <
                                            Constants.nScreenDistance)
                                        {
                                            entity.SendSpawn(clllient, false);
                                            clllient.Send(stringPacket);
                                            clllient.Send(data);
                                            if (entity.MaxHitpoints > 65535)
                                            {
                                                Update upd = new Update(true) { UID = entity.UID };
                                                upd.Append(Update.MaxHitpoints, entity.MaxHitpoints);
                                                upd.Append(Update.Hitpoints, entity.Hitpoints);
                                                clllient.Send(upd);
                                            }

                                        }
                                    }
                                }
                                foreach (var client10 in Program.Values)
                                {
                                    client10.Player.SendSysMessage(name + " has appeared.  Hurry and go defeat the beast!");
                                    client10.MessageBox(name + " has appeared Would you Want to Kill-Monster?",
                                   (p) => { p.Player.Teleport(MapID, x, y); }, null, 20);
                                }
                            }
                        }
                    }
                }
            }
            #endregion
            #region DeadMan
            if ((DateTime.Now.Minute == 36 && DateTime.Now.Second == 10))
            {
                ushort x = 0, y = 0;
                ushort MapID = 39990;
                y = 273;
                x = 368;
                uint id = 417102;
                string name = "DeadMan";
                if (Database.DMaps.LoadMap(MapID))
                {
                    if (Program.DeadMan)
                    {
                        if (Kernel.Maps.ContainsKey(MapID))
                        {
                            var Map = Kernel.Maps[MapID];
                            if (Database.MonsterInformation.MonsterInformations.ContainsKey(id))
                            {
                                Database.MonsterInformation mt = Database.MonsterInformation.MonsterInformations[id];
                                mt.BoundX = x;
                                Program.DeadMan = false;
                                mt.BoundY = y;
                                Entity entity = new Entity(EntityFlag.Monster, false);
                                entity.MapObjType = MapObjectType.Monster;
                                entity.MonsterInfo = mt.Copy();
                                entity.MonsterInfo.Owner = entity;
                                entity.Name = mt.Name;
                                entity.MinAttack = mt.MinAttack;
                                entity.MaxAttack = entity.MagicAttack = mt.MaxAttack;
                                entity.Hitpoints = entity.MaxHitpoints = mt.Hitpoints;
                                entity.Defence = mt.Defence;
                                entity.Body = mt.Mesh;
                                entity.Level = mt.Level;
                                entity.UID = Map.EntityUIDCounter.Next;
                                entity.MapID = MapID;
                                entity.X = x;
                                entity.Boss = 1;
                                entity.Y = y;
                                if (x == 0 || y == 0)
                                {
                                    var cord = Map.RandomCoordinates();
                                    entity.X = cord.Item1;
                                    entity.Y = cord.Item2;
                                    do
                                    {
                                        cord = Map.RandomCoordinates();
                                        entity.X = cord.Item1;
                                        entity.Y = cord.Item2;
                                    }
                                    while (!Map.Floor[entity.X, entity.Y, MapObjectType.Monster]);
                                }

                                Map.AddEntity(entity);
                                Network.GamePackets._String stringPacket =
                new Network.GamePackets._String(true);
                                stringPacket.UID = entity.UID;
                                stringPacket.Type = Network.GamePackets._String.Effect;
                                stringPacket.Texts.Add("MBStandard");
                                Data data = new Data(true);
                                data.UID = entity.UID;
                                data.ID = Network.GamePackets.Data.AddEntity;
                                data.wParam1 = entity.X;
                                data.wParam2 = entity.Y;
                                foreach (Client.GameState clllient in Program.Values)
                                {
                                    if (clllient.Map.ID == entity.MapID)
                                    {
                                        if (Kernel.GetDistance(clllient.Player.X, clllient.Player.Y, entity.X, entity.Y) <
                                            Constants.nScreenDistance)
                                        {
                                            entity.SendSpawn(clllient, false);
                                            clllient.Send(stringPacket);
                                            clllient.Send(data);
                                            if (entity.MaxHitpoints > 65535)
                                            {
                                                Update upd = new Update(true) { UID = entity.UID };
                                                upd.Append(Update.MaxHitpoints, entity.MaxHitpoints);
                                                upd.Append(Update.Hitpoints, entity.Hitpoints);
                                                clllient.Send(upd);
                                            }

                                        }
                                    }
                                }
                                foreach (var client10 in Program.Values)
                                {
                                    client10.Player.SendSysMessage(name + " has appeared.  Hurry and go defeat the beast!");
                                    client10.MessageBox(name + " has appeared Would you Want to Kill-Monster?",
                                   (p) => { p.Player.Teleport(MapID, x, y); }, null, 20);
                                }
                            }
                        }
                    }
                }
            }
            #endregion
            //#region Vampire
            //if ((DateTime.Now.Minute == 45 && DateTime.Now.Second == 10))
            //{
            //    ushort x = 0, y = 0;
            //    ushort MapID = 39990;
            //    y = 104;
            //    x = 226;
            //    uint id = 417114;
            //    string name = "Vampire";
            //    if (Database.DMaps.LoadMap(MapID))
            //    {
            //        if (Program.Vampira)
            //        {
            //            if (Kernel.Maps.ContainsKey(MapID))
            //            {
            //                var Map = Kernel.Maps[MapID];
            //                if (Database.MonsterInformation.MonsterInformations.ContainsKey(id))
            //                {
            //                    Database.MonsterInformation mt = Database.MonsterInformation.MonsterInformations[id];
            //                    mt.BoundX = x;
            //                    Program.Vampira = false;
            //                    mt.BoundY = y;
            //                    Entity entity = new Entity(EntityFlag.Monster, false);
            //                    entity.MapObjType = MapObjectType.Monster;
            //                    entity.MonsterInfo = mt.Copy();
            //                    entity.MonsterInfo.Owner = entity;
            //                    entity.Name = mt.Name;
            //                    entity.MinAttack = mt.MinAttack;
            //                    entity.MaxAttack = entity.MagicAttack = mt.MaxAttack;
            //                    entity.Hitpoints = entity.MaxHitpoints = mt.Hitpoints;
            //                    entity.Defence = mt.Defence;
            //                    entity.Body = mt.Mesh;
            //                    entity.Level = mt.Level;
            //                    entity.UID = Map.EntityUIDCounter.Next;
            //                    entity.MapID = MapID;
            //                    entity.X = x;
            //                    entity.Boss = 1;
            //                    entity.Y = y;
            //                    if (x == 0 || y == 0)
            //                    {
            //                        var cord = Map.RandomCoordinates();
            //                        entity.X = cord.Item1;
            //                        entity.Y = cord.Item2;
            //                        do
            //                        {
            //                            cord = Map.RandomCoordinates();
            //                            entity.X = cord.Item1;
            //                            entity.Y = cord.Item2;
            //                        }
            //                        while (!Map.Floor[entity.X, entity.Y, MapObjectType.Monster]);
            //                    }

            //                    Map.AddEntity(entity);
            //                    Network.GamePackets._String stringPacket =
            //    new Network.GamePackets._String(true);
            //                    stringPacket.UID = entity.UID;
            //                    stringPacket.Type = Network.GamePackets._String.Effect;
            //                    stringPacket.Texts.Add("MBStandard");
            //                    Data data = new Data(true);
            //                    data.UID = entity.UID;
            //                    data.ID = Network.GamePackets.Data.AddEntity;
            //                    data.wParam1 = entity.X;
            //                    data.wParam2 = entity.Y;
            //                    foreach (Client.GameState clllient in Program.Values)
            //                    {
            //                        if (clllient.Map.ID == entity.MapID)
            //                        {
            //                            if (Kernel.GetDistance(clllient.Player.X, clllient.Player.Y, entity.X, entity.Y) <
            //                                Constants.nScreenDistance)
            //                            {
            //                                entity.SendSpawn(clllient, false);
            //                                clllient.Send(stringPacket);
            //                                clllient.Send(data);
            //                                if (entity.MaxHitpoints > 65535)
            //                                {
            //                                    Update upd = new Update(true) { UID = entity.UID };
            //                                    upd.Append(Update.MaxHitpoints, entity.MaxHitpoints);
            //                                    upd.Append(Update.Hitpoints, entity.Hitpoints);
            //                                    clllient.Send(upd);
            //                                }

            //                            }
            //                        }
            //                    }
            //                    foreach (var client10 in Program.Values)
            //                    {
            //                        client10.Player.SendSysMessage(name + " has appeared.  Hurry and go defeat the beast!");
            //                        client10.MessageBox(name + " has appeared Would you Want to Kill-Monster?",
            //                       (p) => { p.Player.Teleport(MapID, x, y); }, null, 20);
            //                    }
            //                }
            //            }
            //        }
            //    }
            //}
            //#endregion
            //#region SwordMaster
            //if (DateTime.Now.Minute == 54 && DateTime.Now.Second == 05)
            //{
            //    ushort x = 0, y = 0;
            //    ushort MapID = 39990;
            //    y = 83;
            //    x = 130;
            //    uint id = 4170;
            //    string name = "SwordMaster";
            //    if (Database.DMaps.LoadMap(MapID))
            //    {
            //        if (Program.SwordMaster)
            //        {
            //            if (Kernel.Maps.ContainsKey(MapID))
            //            {
            //                var Map = Kernel.Maps[MapID];
            //                if (Database.MonsterInformation.MonsterInformations.ContainsKey(id))
            //                {
            //                    Database.MonsterInformation mt = Database.MonsterInformation.MonsterInformations[id];
            //                    mt.BoundX = x;
            //                    Program.SwordMaster = false;
            //                    mt.BoundY = y;
            //                    Entity entity = new Entity(EntityFlag.Monster, false);
            //                    entity.MapObjType = MapObjectType.Monster;
            //                    entity.MonsterInfo = mt.Copy();
            //                    entity.MonsterInfo.Owner = entity;
            //                    entity.Name = mt.Name;
            //                    entity.MinAttack = mt.MinAttack;
            //                    entity.MaxAttack = entity.MagicAttack = mt.MaxAttack;
            //                    entity.Hitpoints = entity.MaxHitpoints = mt.Hitpoints;
            //                    entity.Defence = mt.Defence;
            //                    entity.Body = mt.Mesh;
            //                    entity.Level = mt.Level;
            //                    entity.UID = Map.EntityUIDCounter.Next;
            //                    entity.MapID = MapID;
            //                    entity.X = x;
            //                    entity.Boss = 1;
            //                    entity.Y = y;
            //                    if (x == 0 || y == 0)
            //                    {
            //                        var cord = Map.RandomCoordinates();
            //                        entity.X = cord.Item1;
            //                        entity.Y = cord.Item2;
            //                        do
            //                        {
            //                            cord = Map.RandomCoordinates();
            //                            entity.X = cord.Item1;
            //                            entity.Y = cord.Item2;
            //                        }
            //                        while (!Map.Floor[entity.X, entity.Y, MapObjectType.Monster]);
            //                    }

            //                    Map.AddEntity(entity);
            //                    Network.GamePackets._String stringPacket =
            //                    new Network.GamePackets._String(true);
            //                    stringPacket.UID = entity.UID;
            //                    stringPacket.Type = Network.GamePackets._String.Effect;
            //                    stringPacket.Texts.Add("MBStandard");
            //                    Data data = new Data(true);
            //                    data.UID = entity.UID;
            //                    data.ID = Network.GamePackets.Data.AddEntity;
            //                    data.wParam1 = entity.X;
            //                    data.wParam2 = entity.Y;
            //                    foreach (Client.GameState clllient in Program.Values)
            //                    {
            //                        if (clllient.Map.ID == entity.MapID)
            //                        {
            //                            if (Kernel.GetDistance(clllient.Player.X, clllient.Player.Y, entity.X, entity.Y) <
            //                                Constants.nScreenDistance)
            //                            {
            //                                entity.SendSpawn(clllient, false);
            //                                clllient.Send(stringPacket);
            //                                clllient.Send(data);
            //                                if (entity.MaxHitpoints > 65535)
            //                                {
            //                                    Update upd = new Update(true) { UID = entity.UID };
            //                                    upd.Append(Update.MaxHitpoints, entity.MaxHitpoints);
            //                                    upd.Append(Update.Hitpoints, entity.Hitpoints);
            //                                    clllient.Send(upd);
            //                                }

            //                            }
            //                        }
            //                    }
            //                    foreach (var client10 in Program.Values)
            //                    {
            //                        client10.Player.SendSysMessage(name + " has appeared.  Hurry and go defeat the beast!");
            //                        client10.MessageBox(name + " has appeared Would you Want to Kill-Monster?",
            //                       (p) => { p.Player.Teleport(MapID, x, y); }, null, 20);
            //                    }
            //                }
            //            }
            //        }
            //    }
            //}
            //#endregion
            #endregion
            #endregion
        }
        private void AutoAttackCallback(GameState client, int time)
        {
            if (!Valid(client)) return;
            Time32 Now = new Time32(time);
            if (client.Player.AttackPacket != null || client.Player.VortexPacket != null)
            {
                try
                {
                    if (client.Player.ContainsFlag(Network.GamePackets.Update.Flags.ShurikenVortex))
                    {
                        if (client.Player.VortexPacket != null && client.Player.VortexPacket.ToArray() != null)
                        {
                            if (Now > client.Player.VortexAttackStamp.AddMilliseconds(1400))
                            {
                                client.Player.VortexAttackStamp = Now;
                                client.Player.VortexPacket.AttackType = Attack.Magic;
                                new Game.Attacking.Handle(client.Player.VortexPacket, client.Player, null);
                            }
                        }
                    }
                    else
                    {
                        var AttackPacket = client.Player.AttackPacket;
                        if (AttackPacket != null && AttackPacket.ToArray() != null)
                        {
                            uint AttackType = AttackPacket.AttackType;
                            if (AttackType == Network.GamePackets.Attack.Magic || AttackType == Network.GamePackets.Attack.Melee || AttackType == Network.GamePackets.Attack.Ranged)
                            {
                                if (AttackType == Network.GamePackets.Attack.Magic)
                                {
                                    if (Now > client.Player.AttackStamp.AddSeconds(1))
                                    {
                                        if (AttackPacket.Damage != 12160 &&
                                            AttackPacket.Damage != 12170 &&
                                            AttackPacket.Damage != 12120 &&
                                            AttackPacket.Damage != 12130 &&
                                           // AttackPacket.Damage != 12240 &&
                                            AttackPacket.Damage != 12140 &&
                                            AttackPacket.Damage != 12320 &&
                                            AttackPacket.Damage != 12330 &&
                                            AttackPacket.Damage != 12340 &&
                                            AttackPacket.Damage != 12570 &&
                                            AttackPacket.Damage != 12210)
                                        {
                                            new Game.Attacking.Handle(AttackPacket, client.Player, null);
                                        }
                                    }
                                }

                                else
                                {
                                    int decrease = -300;
                                    if (client.Player.ContainsFlag4(Update.Flags4.xFreezingPelter)) decrease += 1000;
                                    if (client.Player.OnCyclone())
                                        decrease = 700;
                                    if (client.Player.OnSuperman())
                                        decrease = 200;
                                    if (Now > client.Player.AttackStamp.AddMilliseconds((1000 - client.Player.Agility - decrease) * (int)(AttackType == Network.GamePackets.Attack.Ranged ? 1 : 1)))
                                    {
                                        new Game.Attacking.Handle(AttackPacket, client.Player, null);
                                    }
                                }
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    Program.SaveException(e);
                    client.Player.AttackPacket = null;
                    client.Player.VortexPacket = null;
                }
            }
        }
        private void PrayerCallback(GameState client, int time)
        {
            if (!Valid(client)) return;
            Time32 Now = new Time32(time);

            if (client.Player.Reborn > 1)
                return;
            if (!client.Player.ContainsFlag(Network.GamePackets.Update.Flags.Praying))
            {
                foreach (Interfaces.IMapObject ClientObj in client.Screen.Objects)
                {
                    if (ClientObj != null)
                    {
                        if (ClientObj.MapObjType == Game.MapObjectType.Entity)
                        {
                            var Client = ClientObj.Owner;
                            if (Client.Player.ContainsFlag(Network.GamePackets.Update.Flags.CastPray))
                            {
                                if (Kernel.GetDistance(client.Player.X, client.Player.Y, ClientObj.X, ClientObj.Y) <= 3)
                                {
                                    client.Player.AddFlag(Network.GamePackets.Update.Flags.Praying);
                                    client.PrayLead = Client;
                                    client.Player.Action = Client.Player.Action;
                                    Client.Prayers.Add(client);
                                    break;
                                }
                            }
                        }
                    }
                }
            }
            else
            {
                if (client.PrayLead != null)
                {
                    if (Kernel.GetDistance(client.Player.X, client.Player.Y, client.PrayLead.Player.X, client.PrayLead.Player.Y) > 4)
                    {
                        client.Player.RemoveFlag(Network.GamePackets.Update.Flags.Praying);
                        client.PrayLead.Prayers.Remove(client);
                        client.PrayLead = null;
                    }
                }
            }
        }
        private void WorldTournaments(int time)
        {
            Time32 Now = new Time32(time);
            DateTime Now64 = DateTime.Now;

            #region Monk HairStyle
            foreach (var client in Program.GamePool)
            {
                if (client.Player.Class >= 60 && client.Player.Class <= 65)
                {
                    if (client.Player.HairStyle >= 1)
                        client.Player.HairStyle = 0;
                }
                else
                {
                    if (client.Player.HairStyle == 0)
                    {
                        client.Player.HairStyle = 15;
                        client.Player.HairColor = 3;
                    }
                }
            }
            #endregion
            #region Elite GW

            if (!Game.EliteGuildWar.IsWar)
            {
                if (Now64.Hour == 14 && Now64.Second == 0)
                {
                    Game.EliteGuildWar.Start();
                    foreach (var client in Program.Values)
                        client.MessageBox("EliteGuildWar Begin Want Join  ?",
                                 p => { p.Player.Teleport(1002, 285, 158); }, null);
                }
            }
            if (Game.EliteGuildWar.IsWar)
            {
                if (Time32.Now > Game.EliteGuildWar.ScoreSendStamp.AddSeconds(3))
                {
                    Game.EliteGuildWar.ScoreSendStamp = Time32.Now;
                    Game.EliteGuildWar.SendScores();
                }
                if (Now64.Hour == 14 && Now64.Minute == 25)
                {
                    Kernel.SendWorldMessage(new Network.GamePackets.Message("Elite GuildWar will closed 5 Minutes left till End Hurry kick other Guild's.", System.Drawing.Color.White, Network.GamePackets.Message.Center), Program.Values);
                }
            }

            if (Game.EliteGuildWar.IsWar)
            {
                if (Now64.Hour == 14 && Now64.Minute == 30 && Now64.Second == 1)
                {
                    Game.EliteGuildWar.End();
                    {
                        Kernel.SendWorldMessage(new Network.GamePackets.Message("EliteGuiLD War Ended.", System.Drawing.Color.White, Network.GamePackets.Message.Center), Program.Values);
                    }
                }
            }
            #endregion
            #region  EL Salah by ahmed
            #region ELfajr
            if ((Now64.Hour == 3 && Now64.Minute == 24 && Now64.Second == 0) )
            {
                Kernel.SendWorldMessage(new Message("7an EL2an mo3d Salat el Fajr !", Color.White, Message.BroadcastMessage), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox(" Dos ok hyodyk tc syb acc o ro7 sly? o ta5od 10k cps",
                    p => { p.Player.ConquerPoints += 10000; }, null, 20);
            }
            #endregion
            #region Elzohr
            if ((Now64.Hour == 11 && Now64.Minute == 46 && Now64.Second == 0))
            {
                Kernel.SendWorldMessage(new Message("7an El2an mo3d Salat el Zohr !", Color.White, Message.BroadcastMessage), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox(" Dos ok hyodyk tc syb acc o ro7 sly? o ta5od 10k cps",
                    p => { p.Player.ConquerPoints += 10000; }, null, 20);
            }
            #endregion
            #region El 3asr
            if ((Now64.Hour == 15 && Now64.Minute == 14 && Now64.Second == 0))
            {
                Kernel.SendWorldMessage(new Message(" 7an El2an mo3d Salat el 3sr !", Color.White, Message.BroadcastMessage), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox(" Dos ok hyodyk tc syb acc o ro7 sly? o ta5od 10k cps",
                    p => { p.Player.ConquerPoints += 10000; }, null, 20);
            }
            #endregion
            #region salat el m8rb
            if ((Now64.Hour == 18 && Now64.Minute == 32 && Now64.Second == 0))
            {
                Kernel.SendWorldMessage(new Message("7an El2an mo3d Salat el m8rb !", Color.White, Message.BroadcastMessage), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox(" Dos ok hyodyk tc syb acc o ro7 sly? o ta5od 10k cps",
                    p => { p.Player.ConquerPoints += 10000; }, null, 20);
            }
            #endregion
            #region Salat el 34a
            if ((Now64.Hour == 19 && Now64.Minute == 57 && Now64.Second == 0))
            {
                Kernel.SendWorldMessage(new Message("7an El2an mo3d Salat el 34aa2 !", Color.White, Message.BroadcastMessage), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox(" Dos ok hyodyk tc syb acc o ro7 sly? o ta5od 10k cps",
                     p => { p.Player.ConquerPoints += 10000; }, null, 20);
            }
            #endregion
            #endregion
            #region Clan War
            if (Now64.DayOfWeek == DayOfWeek.Saturday || Now64.DayOfWeek == DayOfWeek.Sunday || Now64.DayOfWeek == DayOfWeek.Monday || Now64.DayOfWeek == DayOfWeek.Tuesday || Now64.DayOfWeek == DayOfWeek.Wednesday || Now64.DayOfWeek == DayOfWeek.Thursday)
            {
                if ((Now64.Hour == 18) && Now64.Minute == 00 && Now64.Second == 15 && !ClanWar.IsWar)
                {
                    Game.ClanWar.Start();
                    ClanWarAI = false;
                    if (Now64.Hour != 8)
                    {
                        ClanWarAI = Now64.Hour != 8;
                        foreach (var client in Program.Values)
                            if (client.Player.GuildID != 0)
                                client.MessageBox("ClanWar Has Begun! Would You Like To Join This War ...?",
                                    p => { p.Player.Teleport(1002, 284, 164); }, null);
                    }
                }
            }
            if (Now64.Hour == 18 && Now64.Minute == 10 && !ClanWarAI)
            {
                ClanWarAI = true;
                foreach (var client in Program.Values)
                    if (client.Player.GuildID != 0)
                        client.MessageBox("ClanWar Has Begun! Would You Like To Join This War ...?",
                            p => { p.Player.Teleport(1002, 295, 230); }, null);
            }
            if ((Now64.Hour == 19) && Now64.Minute == 00 && ClanWar.IsWar)
            {
                Game.ClanWar.End();
            }
            if (Game.ClanWar.IsWar)
            {
                if (Time32.Now > Game.ClanWar.ScoreSendStamp.AddSeconds(3))
                {
                    Game.ClanWar.ScoreSendStamp = Time32.Now;
                    Game.ClanWar.SendScores();
                }

            }
            #endregion
            #region Union War [19H] To [20H]
            if (Now64.DayOfWeek == DayOfWeek.Saturday || Now64.DayOfWeek == DayOfWeek.Sunday || Now64.DayOfWeek == DayOfWeek.Monday || Now64.DayOfWeek == DayOfWeek.Tuesday || Now64.DayOfWeek == DayOfWeek.Wednesday || Now64.DayOfWeek == DayOfWeek.Thursday)
            {
                if ((Now64.Hour == 19) && Now64.Minute == 00 && Now64.Second == 10 && !UnionWar.IsWar)
                {
                    Game.UnionWar.Start();
                    UnionWarAI = false;
                    if (Now64.Hour != 8)
                    {
                        UnionWarAI = Now64.Hour != 8;
                        foreach (var client in Program.Values)
                            if (client.UnionID != 0)
                                client.MessageBox("Union War has begun! Would you like to join?",
                                    p => { p.Player.Teleport(1002, 348, 247); }, null);
                    }
                }
                if (Now64.Hour == 19 && Now64.Minute == 10 && !UnionWarAI)
                {
                    UnionWarAI = true;
                    foreach (var client in Program.Values)
                        if (client.UnionID != 0)
                            client.MessageBox("Union has begun Would you like to join?",
                                p => { p.Player.Teleport(1002, 292, 191); }, null);
                }
                if ((Now64.Hour == 20) && Now64.Minute == 00 && UnionWar.IsWar)
                {
                    Game.UnionWar.End();
                }
                if (Game.UnionWar.IsWar)
                {
                    if (Time32.Now > Game.UnionWar.ScoreSendStamp.AddSeconds(3))
                    {
                        Game.UnionWar.ScoreSendStamp = Time32.Now;
                        Game.UnionWar.SendScores();
                    }
                }
            }
            #endregion
            #region Mr/Ms Conquer
            //   if ()
            if (DateTime.Now.Hour == 19 && DateTime.Now.Minute == 31 && Now64.Second == 15)
            {
                Kernel.SendWorldMessage(new Message("Mr/Ms Conquer War began! Go Twin city ", Color.Red, Message.BroadcastMessage), Program.Values);
                foreach (var client in Program.Values)

                    client.MessageBox("Mr/Ms Conquer  began! Would you like to join Priz ?",
                        p => { p.Player.Teleport(1002, 290, 193); }, null, 60);
            }
            #endregion            
            #region All Quest
            #region Fb&SS
            if (Now64.Minute == 25 && Now64.Second == 10)
            {
                Kernel.SendWorldMessage(new Message(" Fast blade and ScentSword war is began ", Color.White, Message.TopLeft), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("Fast blade and ScentSword began Would you like to join?",
                    p => { p.Player.Teleport(1002, 298, 231); }, null, 20);
            }
            #endregion            
            #region Topguild
            if (Now64.Minute == 35 && Now64.Second == 10)
            {
                Kernel.SendWorldMessage(new Message("Hero Guild  began ", Color.White, Message.TopLeft), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("Hero Guild began! Would you like to join?",
                    p => { p.Player.Teleport(1002, 293, 229); }, null, 20);
            }
            #endregion
            #region SuperGuildWar
            if ((Now64.Hour == 21 && Now64.Minute == 5 && Now64.Second == 0) && (Now64.Day == 1 || Now64.Day == 7 || Now64.Day == 14 || Now64.Day == 21))
            {
                Kernel.SendWorldMessage(new Message("Super Guild War now work will end at 21:00 Server time have Chance To Get [5.000.000] ConquerPoints ", Color.White, Message.BroadcastMessage), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("Super Guild War now work will end at 21:00 Server time?",
                    p => { p.Player.Teleport(1002, 224, 237); }, null, 20);
            }
            #endregion
            #region SuperGuildWar
            if (SuperGuildWar.IsWar)
            {
                if (Time32.Now > SuperGuildWar.ScoreSendStamp.AddSeconds(3))
                {
                    SuperGuildWar.ScoreSendStamp = Time32.Now;
                    SuperGuildWar.SendScores();
                }
            }
            if ((Now64.Hour >= 01 && Now64.Hour <= 21) && (Now64.Day == 1 || Now64.Day == 7 || Now64.Day == 14 || Now64.Day == 21))
            {
                if (!SuperGuildWar.IsWar)
                {
                    SuperGuildWar.Start();
                    foreach (var client in Program.Values)
                        if (client.Player.GuildID != 0)
                            client.MessageBox(" Super GuildWar has begun Would you like to join?",
                                p => { p.Player.Teleport(1002, 224, 237); }, null);
                }
            }
            if (SuperGuildWar.IsWar)
            {
                if (Now64.Hour == 22 && Now64.Second <= 01)
                {
                    SuperGuildWar.End();
                }
            }
            #endregion
            #region GuildWar
            if ((Now64.Hour == 20 && Now64.Minute == 5 && Now64.Second == 0) && (Now64.DayOfWeek == DayOfWeek.Friday))
            {
                Kernel.SendWorldMessage(new Message("Guild War now work will end at 21:00 Server time have Chance To Get [5.000.000] !", Color.White, Message.BroadcastMessage), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox(" Guild War now work will end at 21:00 Server time?",
                    p => { p.Player.Teleport(1002, 224, 237); }, null, 20);
            }
            #endregion
            #region Elite PK Tournament
            if (((Now64.DayOfWeek == DayOfWeek.Friday && Now64.Hour == ElitePK.EventTime) && Now64.Minute >= 55) && !ElitePKTournament.TimersRegistered)
            {
                //ElitePK.EventTime = DateTime.Now.Hour;
                ElitePKTournament.RegisterTimers();
                ElitePKBrackets brackets = new ElitePKBrackets(true, 0);
                brackets.Type = ElitePKBrackets.EPK_State;
                brackets.OnGoing = true;
                foreach (var client in Program.Values)
                {
                    client.ClaimedElitePk = 0;
                    client.Send(brackets);
                    foreach (Client.GameState Client in Kernel.GamePool.Values)
                    {
                        if (client.Map.BaseID != 6001 && client.Map.BaseID != 6000 && !client.Player.Dead)
                        {
                            EventAlert alert = new EventAlert
                            {
                                StrResID = 10533,
                                Countdown = 60,
                                UK12 = 1
                            };
                            client.Player.StrResID = 10533;
                            client.Send(alert);
                        }
                    }
                    #region RemoveTopElite
                    var EliteChampion = Network.GamePackets.TitlePacket.Titles.ElitePKChamption_High;
                    var EliteSecond = Network.GamePackets.TitlePacket.Titles.ElitePK2ndPlace_High;
                    var EliteThird = Network.GamePackets.TitlePacket.Titles.ElitePK3ndPlace_High;
                    var EliteEightChampion = Network.GamePackets.TitlePacket.Titles.ElitePKChamption_Low;
                    var EliteEightSecond = Network.GamePackets.TitlePacket.Titles.ElitePK2ndPlace_Low;
                    var EliteEightThird = Network.GamePackets.TitlePacket.Titles.ElitePK3ndPlace_Low;
                    var EliteEight = Network.GamePackets.TitlePacket.Titles.ElitePKTopEight_Low;
                    if (client.Player.Titles.ContainsKey(EliteChampion))
                        client.Player.RemoveTopStatus((ulong)EliteChampion);
                    if (client.Player.Titles.ContainsKey(EliteSecond))
                        client.Player.RemoveTopStatus((ulong)EliteSecond);
                    if (client.Player.Titles.ContainsKey(EliteThird))
                        client.Player.RemoveTopStatus((ulong)EliteThird);
                    if (client.Player.Titles.ContainsKey(EliteEightChampion))
                        client.Player.RemoveTopStatus((ulong)EliteEightChampion);
                    if (client.Player.Titles.ContainsKey(EliteEightSecond))
                        client.Player.RemoveTopStatus((ulong)EliteEightSecond);
                    if (client.Player.Titles.ContainsKey(EliteEightThird))
                        client.Player.RemoveTopStatus((ulong)EliteEightThird);
                    if (client.Player.Titles.ContainsKey(EliteEight))
                        client.Player.RemoveTopStatus((ulong)EliteEight);
                    #endregion
                }
            }
            if ((((Now64.Hour == ElitePK.EventTime + 1)) && Now64.Minute >= 10) && ElitePKTournament.TimersRegistered)
            {
                bool done = true;
                foreach (var epk in ElitePKTournament.Tournaments)
                    if (epk.Players.Count != 0)
                        done = false;
                if (done)
                {
                    ElitePKTournament.TimersRegistered = false;
                    ElitePKBrackets brackets = new ElitePKBrackets(true, 0);
                    brackets.Type = ElitePKBrackets.EPK_State;
                    brackets.OnGoing = false;
                    foreach (var client in Program.Values)
                        client.Send(brackets);
                }
            }
            #endregion
            #region Team & SKill PK
            if (Now64.DayOfWeek == DayOfWeek.Saturday && Now64.Hour == 18 && Now64.Minute == 55 && Now64.Second <= 0)
            {
                TeamElitePk.TeamTournament.Open();
                Kernel.SendWorldMessage(new Message("The Team PK Tournament has start at 18:55. Prepare yourself and sign up for it as a team!", Color.White, Message.BroadcastMessage), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("The Team PK Tournament began! Would you like to join Prize ?",
                    p => { p.Player.Teleport(1002, 304, 143); }, null, 20);
            }
            if (Now64.DayOfWeek == DayOfWeek.Wednesday && Now64.Hour == 19 && Now64.Minute == 45 && Now64.Second <= 0)
            {
                TeamElitePk.SkillTeamTournament.Open();
                Kernel.SendWorldMessage(new Message("The Skill Team PK Tournament will start at 19:45. Prepare yourself and sign up for it as a team!", Color.White, Message.BroadcastMessage), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("The Skill Team PK Tournament began! Would you like to join, Prize?",
                    p => { p.Player.Teleport(1002, 296, 143); }, null, 20);
            }
            #endregion
            #region GuildWar
            if (GuildWar.IsWar)
            {
                if (Time32.Now > GuildWar.ScoreSendStamp.AddSeconds(3))
                {
                    GuildWar.ScoreSendStamp = Time32.Now;
                    GuildWar.SendScores();
                }

            }
            if ((Now64.Hour >= 01 && Now64.Hour <= 20) && Now64.DayOfWeek == DayOfWeek.Friday)
            {
                if (!GuildWar.IsWar)
                {
                    GuildWar.Start();
                    foreach (Client.GameState client in Kernel.GamePool.Values)
                    {
                        if (client.Map.BaseID != 6001 && client.Map.BaseID != 6000 && !client.Player.Dead)
                        {
                            EventAlert alert = new EventAlert
                            {
                                StrResID = 10515,
                                Countdown = 60,
                                UK12 = 1
                            };
                            client.Player.StrResID = 10515;
                            client.Send(alert);
                        }
                    }
                }
            }
            if (GuildWar.IsWar)
            {
                if (Now64.Hour == 22 && Now64.Second <= 01)
                {
                    GuildWar.Flame10th = false;
                    GuildWar.End();
                }
            }
            #endregion
            #region Capture the flag [19H] Saturday
            if (Now64.DayOfWeek == DayOfWeek.Saturday)
            {
                if (Copra_Times.Start.CTF && !CaptureTheFlag.IsWar)
                {
                    CaptureTheFlag.IsWar = true;
                    CaptureTheFlag.StartTime = DateTime.Now;
                    foreach (var guild in Kernel.Guilds.Values)
                    {
                        guild.CTFFlagScore = 0;
                        guild.CTFPoints = 0;
                    }
                    foreach (Client.GameState client in Kernel.GamePool.Values)
                    {
                        if (client.Map.BaseID != 6001 && client.Map.BaseID != 6000 && !client.Player.Dead)
                        {
                            EventAlert alert = new EventAlert
                            {
                                StrResID = 10539,
                                Countdown = 60,
                                UK12 = 1
                            };
                            client.Player.StrResID = 10539;
                            client.Send(alert);
                        }
                    }
                }
            }
            if (CaptureTheFlag.IsWar && CTF != null)
            {
                Program.World.CTF.SendUpdates();
                if (Now64 > CaptureTheFlag.StartTime.AddHours(1))
                {
                    CaptureTheFlag.IsWar = false;
                    CaptureTheFlag.Close();
                }
            }
            if (CTF != null)
                CTF.SpawnFlags();
            #endregion
            #region Tops
            #region ConquerPK
            if (Now64.Minute == 00 && Now64.Second == 05)
            {
                Kernel.SendWorldMessage(new Message("ConquerPK  began ", Color.White, Message.TopLeft), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("ConquerPK began! Would you like to join?",
                    p => { p.Player.Teleport(1002, 301, 271); }, null, 20);
            }
            #endregion
            #region DemonHellPK
            if (Now64.Minute == 04 && Now64.Second == 05)
            {
                Kernel.SendWorldMessage(new Message("DemonHellPK  began ", Color.White, Message.TopLeft), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("DemonHellPK began! Would you like to join?",
                    p => { p.Player.Teleport(1002, 301, 271); }, null, 20);
            }
            #endregion
            #region HorsePK
            if (Now64.Minute == 08 && Now64.Second == 05)
            {
                Kernel.SendWorldMessage(new Message("HorsePK  began ", Color.White, Message.TopLeft), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("HorsePK began! Would you like to join?",
                    p => { p.Player.Teleport(1002, 301, 271); }, null, 20);
            }
            #endregion
            #region SpeedPK
            if (Now64.Minute == 12 && Now64.Second == 05)
            {
                Kernel.SendWorldMessage(new Message("SpeedPK  began ", Color.White, Message.TopLeft), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("SpeedPK began! Would you like to join?",
                    p => { p.Player.Teleport(1002, 301, 271); }, null, 20);
            }
            #endregion
            #region The Prince
            if (Now64.Minute == 16 && Now64.Second == 05)
            {
                Kernel.SendWorldMessage(new Message("The Prince  began ", Color.White, Message.TopLeft), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("The Prince began! Would you like to join?",
                    p => { p.Player.Teleport(1002, 301, 271); }, null, 20);
            }
            #endregion
            #region The Duke
            if (Now64.Minute == 20 && Now64.Second == 05)
            {
                Kernel.SendWorldMessage(new Message("The Duke  began ", Color.White, Message.TopLeft), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("The Duke began! Would you like to join?",
                    p => { p.Player.Teleport(1002, 301, 271); }, null, 20);
            }
            #endregion
            #region ChampionPK
            if (Now64.Minute == 24 && Now64.Second == 05)
            {
                Kernel.SendWorldMessage(new Message("ChampionPK  began ", Color.White, Message.TopLeft), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("ChampionPK began! Would you like to join?",
                    p => { p.Player.Teleport(1002, 301, 271); }, null, 20);
            }
            #endregion
            #region Final-WaR
            if (Now64.Minute == 28 && Now64.Second == 05)
            {
                Kernel.SendWorldMessage(new Message("Final-WaR  began ", Color.White, Message.TopLeft), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("Final-WaR began! Would you like to join?",
                    p => { p.Player.Teleport(1002, 301, 271); }, null, 20);
            }
            #endregion
            #region SuperPK
            if (Now64.Minute == 32 && Now64.Second == 05)
            {
                Kernel.SendWorldMessage(new Message("SuperPK  began ", Color.White, Message.TopLeft), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("SuperPK began! Would you like to join?",
                    p => { p.Player.Teleport(1002, 301, 271); }, null, 20);
            }
            #endregion
            #region The C.P.S
            if (Now64.Minute == 36 && Now64.Second == 05)
            {
                Kernel.SendWorldMessage(new Message("The C.P.S  began ", Color.White, Message.TopLeft), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("The C.P.S began! Would you like to join?",
                    p => { p.Player.Teleport(1002, 301, 271); }, null, 20);
            }
            #endregion
            #region Hendy-Star
            if (Now64.Minute == 40 && Now64.Second == 05)
            {
                Kernel.SendWorldMessage(new Message("Hendy-Star  began ", Color.White, Message.TopLeft), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("Hendy-Star began! Would you like to join?",
                    p => { p.Player.Teleport(1002, 301, 271); }, null, 20);
            }
            #endregion
            #region Class PK
            if (Now64.Minute == 44 && Now64.Second == 05)
            {
                Kernel.SendWorldMessage(new Message("Class PK  began ", Color.White, Message.TopLeft), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("Class PK began! Would you like to join?",
                    p => { p.Player.Teleport(1002, 301, 271); }, null, 20);
            }
            #endregion
            #region Dead World
            if (Now64.Minute == 48 && Now64.Second == 05)
            {
                Kernel.SendWorldMessage(new Message("Dead World  began ", Color.White, Message.TopLeft), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("Dead World began! Would you like to join?",
                    p => { p.Player.Teleport(1002, 301, 271); }, null, 20);
            }
            #endregion
            #region WhtenamePK
            if (Now64.Minute == 52 && Now64.Second == 05)
            {
                Kernel.SendWorldMessage(new Message("WhtenamePK  began ", Color.White, Message.TopLeft), Program.Values);
                foreach (var client in Program.Values)
                    client.MessageBox("WhtenamePK began! Would you like to join?",
                    p => { p.Player.Teleport(1002, 301, 271); }, null, 20);
            }
            #endregion
            #region HeroOFGame [30]
            if (DateTime.Now.Minute == 30)
            {
                HeroOfGame.CheakUp();
            }
            #endregion
            #endregion
             
        }
        DateTime LastPerfectionSort = DateTime.Now;

        private void ServerFunctions(int time)
        {
            if (DateTime.Now >= LastPerfectionSort.AddHours(1))
            {
                Program.Save();
                #region Auto Clear Nulled Items
                Database.ConquerItemTable.ClearNulledItems();
                #endregion
                LastPerfectionSort = DateTime.Now;
                new MsgUserAbilityScore().GetRankingList();
                new MsgEquipRefineRank().UpdateRanking();
                new MsgRankMemberShow().UpdateBestEntity();
            }



            var kvpArray = Kernel.GamePool.ToArray();
            foreach (var kvp in kvpArray)
                if (kvp.Value == null || kvp.Value.Player == null)
                    Kernel.GamePool.Remove(kvp.Key);
            Program.Values = Kernel.GamePool.Values.ToArray();

            Console.Title = Constants.ServerName + " -- Entitys online: " + Kernel.GamePool.Count + "/" + Program.PlayerCap;

            if (Kernel.GamePool.Count > Program.MaxOn)
            {
                Program.MaxOn = Kernel.GamePool.Count;
            }
            Console.Title = Constants.ServerName + " -- Entitys online: " + Kernel.GamePool.Count + " / Max online: " + Program.MaxOn + "";
            new Database.MySqlCommand(Database.MySqlCommandType.UPDATE).Update("configuration").Set("GuildID", Game.ConquerStructures.Society.Guild.GuildCounter.Now).Set("MaxOnline", Program.MaxOn).Set("ItemUID", ConquerItem.ItemUID.Now).Where("Server", Constants.ServerName).Execute();
            Database.EntityVariableTable.Save(0, Program.Vars);
            if (Kernel.BlackSpoted.Values.Count > 0)
            {
                foreach (var spot in Kernel.BlackSpoted.Values)
                {
                    if (Time32.Now >= spot.BlackSpotStamp.AddSeconds(spot.BlackSpotStepSecs))
                    {
                        if (spot.Dead && spot.EntityFlag == EntityFlag.Entity)
                        {
                            foreach (var h in Program.Values)
                            {
                                h.Send(Program.BlackSpotPacket.ToArray(false, spot.UID));
                            }
                            Kernel.BlackSpoted.Remove(spot.UID);
                            continue;
                        }
                        foreach (var h in Program.Values)
                        {
                            h.Send(Program.BlackSpotPacket.ToArray(false, spot.UID));
                        }
                        spot.IsBlackSpotted = false;
                        Kernel.BlackSpoted.Remove(spot.UID);
                    }
                }
            }
            DateTime Now = DateTime.Now;

            if (Now > Game.ConquerStructures.Broadcast.LastBroadcast.AddMinutes(1))
            {
                if (Game.ConquerStructures.Broadcast.Broadcasts.Count > 0)
                {
                    Game.ConquerStructures.Broadcast.CurrentBroadcast = Game.ConquerStructures.Broadcast.Broadcasts[0];
                    Game.ConquerStructures.Broadcast.Broadcasts.Remove(Game.ConquerStructures.Broadcast.CurrentBroadcast);
                    Game.ConquerStructures.Broadcast.LastBroadcast = Now;
                    Kernel.SendWorldMessage(new Network.GamePackets.Message(Game.ConquerStructures.Broadcast.CurrentBroadcast.Message, "ALLUSERS", Game.ConquerStructures.Broadcast.CurrentBroadcast.EntityName, System.Drawing.Color.Red, Network.GamePackets.Message.BroadcastMessage), Program.Values);
                }
                else
                    Game.ConquerStructures.Broadcast.CurrentBroadcast.EntityID = 1;
            }


            if (Now > Program.LastRandomReset.AddMinutes(30))
            {
                Program.LastRandomReset = Now;
                Kernel.Random = new FastRandom(Program.RandomSeed);
            }
            Program.Today = Now.DayOfWeek;
        }
        DateTime Now64 = DateTime.Now;


        private void ArenaFunctions(int time)
        {
            Game.Arena.EngagePlayers();
            Game.Arena.CheckGroups();
            Game.Arena.VerifyAwaitingPeople();
            Game.Arena.Reset();
        }
        #region Funcs
        public static void Execute(Action<int> action, int timeOut = 0, ThreadPriority priority = ThreadPriority.Normal)
        {
            GenericThreadPool.Subscribe(new LazyDelegate(action, timeOut, priority));
        }
        public static void Execute<T>(Action<T, int> action, T param, int timeOut = 0, ThreadPriority priority = ThreadPriority.Normal)
        {
            GenericThreadPool.Subscribe<T>(new LazyDelegate<T>(action, timeOut, priority), param);
        }
        public static IDisposable Subscribe(Action<int> action, int period = 1, ThreadPriority priority = ThreadPriority.Normal)
        {
            return GenericThreadPool.Subscribe(new TimerRule(action, period, priority));
        }
        public static IDisposable Subscribe<T>(Action<T, int> action, T param, int timeOut = 0, ThreadPriority priority = ThreadPriority.Normal)
        {
            return GenericThreadPool.Subscribe<T>(new TimerRule<T>(action, timeOut, priority), param);
        }
        public static IDisposable Subscribe<T>(TimerRule<T> rule, T param, StandalonePool pool)
        {
            return pool.Subscribe<T>(rule, param);
        }
        public static IDisposable Subscribe<T>(TimerRule<T> rule, T param, StaticPool pool)
        {
            return pool.Subscribe<T>(rule, param);
        }
        public static IDisposable Subscribe<T>(TimerRule<T> rule, T param)
        {
            return GenericThreadPool.Subscribe<T>(rule, param);
        }
        #endregion

        internal void SendServerMessaj(string p)
        {
            Kernel.SendWorldMessage(new Message(p, System.Drawing.Color.Red, Message.TopLeft), Program.Values);
        }
    }
}
            #endregion