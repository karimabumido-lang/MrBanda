using System;

using System.Collections.Generic;

using System.Linq;

using System.Text;

using Mr_Panda.Database;

namespace Mr_Panda
{
    public class VIPDays
    {

        public DateTime StartOn, EndOn;

        public byte Level, OLDLevel;

        public Time32 CheckStamp = Time32.Now;

        public void Insert(DateTime _StartOn, DateTime _EndOn, byte _Level, byte _OLDLevel, Client.GameState client)
        {

            this.StartOn = _StartOn;

            this.EndOn = _EndOn;

            this.Level = _Level;

            this.OLDLevel = _OLDLevel;

            client.Player.VIPLevel = this.Level;

            #region Insert

            using (var cmd = new MySqlCommand(MySqlCommandType.SELECT).Select("vipdays").Where("UID", client.Player.UID))

            using (var reader = new MySqlReader(cmd))
            {

                if (!reader.Read())

                    using (var cmds = new MySqlCommand(MySqlCommandType.INSERT))

                        cmds.Insert("vipdays").Insert("UID", client.Player.UID).Execute();

            }

            #endregion

            this.Save(client);

            client.Send("Your VIP, Now level " + this.Level + " will end in " + this.EndOn + "");

        }

        public void Check(Client.GameState client)
        {

            if (DateTime.Now >= this.EndOn)
            {

                client.Player.VIPLevel = this.OLDLevel;

                this.Level = 0;

                this.OLDLevel = 0;

                this.Delete(client);

                client.Send("Your VIP, is ended, Now your VIP level is " + client.Player.VIPLevel + "");

            }

            this.CheckStamp = Time32.Now;

        }

        public static void Load(Client.GameState c)
        {

            using (var cmd = new MySqlCommand(MySqlCommandType.SELECT).Select("vipdays").Where("UID", c.Player.UID))

            using (var reader = new MySqlReader(cmd))
            {

                if (reader.Read())
                {

                    c.VIPDays.Level = reader.ReadByte("Level");

                    c.VIPDays.OLDLevel = reader.ReadByte("OLDLevel");

                    c.VIPDays.StartOn = Kernel.FromDateTimeInt(reader.ReadUInt64("StartOn"));

                    c.VIPDays.EndOn = Kernel.FromDateTimeInt(reader.ReadUInt64("EndOn"));

                }

            }

        }

        public void Save(Client.GameState client)
        {

            Database.MySqlCommand cmd = new Database.MySqlCommand(Database.MySqlCommandType.UPDATE);

            cmd.Update("vipdays").Set("Level", this.Level).Set("OLDLevel", this.OLDLevel).Set("StartOn", Kernel.ToDateTimeInt(this.StartOn)).Set("EndOn", Kernel.ToDateTimeInt(this.EndOn))

            .Where("UID", client.Player.UID).Execute();

        }

        public void Delete(Client.GameState client)
        {

            MySqlCommand cmd = new MySqlCommand(MySqlCommandType.DELETE);

            cmd.Delete("vipdays", "UID", client.Player.UID).Execute();

        }

    }

}