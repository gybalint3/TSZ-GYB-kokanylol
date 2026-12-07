using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;


namespace TSZ_GYB_kokanylol
{
    public partial class Form1 : Form
    {
        // A 10 játékos neve a kódban eltárolva (0-4 = 1. csapat, 5-9 = 2. csapat)
        private readonly string[] playernames = new string[]
        {
            "Gáspár ork",
            "Shadowraper",
            "Trükkös török",
            "laciclaci",
            "Bucka 3",
            "Larpitelek",
            "Balástyai rém",
            "Copper DIH Owl",
            "Görcs",
            "Derem Watkins Junior"
        };

        private static readonly Random rnd = new Random();

        private List<Player> players;
        private List<Champion> champions;
        private List<Item> itemPool;

        // Futásidőben létrehozott vezérlők (nem kell a designerben felvenni)
        private PictureBox[] abilityBoxes = new PictureBox[4];
        private Label statsLabel;

        public Form1()
        {
            InitializeComponent();

            string imagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "imgs", "lolhattér próba.webp");
            if (File.Exists(imagePath))
            {
                this.BackgroundImage = Image.FromFile(imagePath);
            }

            // Adatok betöltése / generálása
            champions = LoadChampions();
            itemPool = CreateItemPool();

            if (champions.Count < 5)
            {
                MessageBox.Show("Legalább 5 champion kép kell az imgs\\champelk mappába!",
                                "Hiba", MessageBoxButtons.OK, MessageBoxIcon.Error);
                champions = new List<Champion>();
                players = new List<Player>();
            }
            else
            {
                players = GeneratePlayers();
                AssignChampions();
            }

            BuildChampionPanel();

            // Dropdown feltöltése a tömbből (InitializeComponent UTÁN)
            comboBox1.Items.AddRange(playernames);
            comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox1.SelectedIndex = 0;
        }

        // A Form1.Designer.cs erre az eseménykezelőre hivatkozik (this.Load += ...)
        private void Form1_Load(object sender, EventArgs e)
        {
        }

        // ------------------------------------------------------------------
        // UI
        // ------------------------------------------------------------------

        // A vezérlők a panel2-ben vannak, ezért oda is tesszük az újakat
        // (a pictureBox1 a champ ikon, a labelChamp a champ neve - mindkettő a designerben van)
        private void BuildChampionPanel()
        {
            pictureBox1.BackgroundImageLayout = ImageLayout.Stretch;

            for (int i = 0; i < 4; i++)
            {
                abilityBoxes[i] = new PictureBox
                {
                    Location = new Point(170 + i * 72, 54),
                    Size = new Size(64, 64),
                    SizeMode = PictureBoxSizeMode.StretchImage,
                    BackColor = Color.Transparent
                };
                panel2.Controls.Add(abilityBoxes[i]);
            }

            labelChamp.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            labelChamp.ForeColor = Color.Cyan;

            statsLabel = new Label
            {
                Location = new Point(33, 215),
                AutoSize = true,
                BackColor = Color.Transparent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold)
            };
            panel2.Controls.Add(statsLabel);
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBox1.SelectedIndex < 0) return;

            label1.Text = "Kiválasztott játék: " + comboBox1.SelectedItem.ToString();

            if (players == null || comboBox1.SelectedIndex >= players.Count) return;
            ShowPlayer(players[comboBox1.SelectedIndex]);
        }

        private void ShowPlayer(Player p)
        {
            labelChamp.Text = p.Champ.Name;
            pictureBox1.BackgroundImage = LoadImage(p.Champ.IconPath);

            for (int i = 0; i < 4; i++)
                abilityBoxes[i].Image = LoadImage(p.Champ.AbilityPaths[i]);

            string items = p.Items.Count == 0
                ? "-"
                : string.Join(", ", p.Items.Select(it => it.Name));

            statsLabel.Text =
                "Csapat: " + (p.Team == 0 ? "Kék" : "Piros") + Environment.NewLine +
                "Szint: " + p.Level + Environment.NewLine +
                "HP: " + p.TotalHp + Environment.NewLine +
                "Gold: " + p.Gold + Environment.NewLine +
                "Kill: " + p.Kills + Environment.NewLine +
                "Itemek (" + p.Items.Count + "/6): " + items;
        }

        private void button_kilepes_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        // ------------------------------------------------------------------
        // Adatgenerálás
        // ------------------------------------------------------------------

        private List<Player> GeneratePlayers()
        {
            var list = new List<Player>();
            int prevLevel = rnd.Next(1, 19);                  // az első játékos szintje teljesen random

            for (int i = 0; i < playernames.Length; i++)
            {
                // a többi: az előző szint +-5, 1 és 18 közé szorítva
                int level = (i == 0)
                    ? prevLevel
                    : Math.Max(1, Math.Min(18, prevLevel + rnd.Next(-5, 6)));
                prevLevel = level;

                var p = new Player
                {
                    Name = playernames[i],
                    Team = i / 5,
                    Level = level,
                    BaseHp = rnd.Next(500, 700) + level * 90,   // "kókány" hp
                    Gold = rnd.Next(0, 1001),
                    Kills = rnd.Next(0, 15)
                };

                // a gold alapján 0-6 item, komponensek nélkül
                int itemCount = Math.Min(6, p.Gold / 170);
                p.Items = itemPool.OrderBy(_ => rnd.Next()).Take(itemCount).ToList();

                list.Add(p);
            }
            return list;
        }

        // Csapaton belül minden champ csak egyszer, a két csapat között ismétlődhet
        private void AssignChampions()
        {
            for (int team = 0; team < 2; team++)
            {
                var pool = champions.OrderBy(_ => rnd.Next()).ToList();   // csapatonként új keverés
                var members = players.Where(p => p.Team == team).ToList();

                for (int i = 0; i < members.Count; i++)
                    members[i].Champ = pool[i];
            }
        }

        private List<Item> CreateItemPool()
        {
            return new List<Item>
            {
                new Item { Name = "Long Sword",        Cost = 350,  BonusHp = 0   },
                new Item { Name = "Ruby Crystal",      Cost = 400,  BonusHp = 150 },
                new Item { Name = "Giant's Belt",      Cost = 900,  BonusHp = 350 },
                new Item { Name = "Warmog's Armor",    Cost = 3100, BonusHp = 800 },
                new Item { Name = "Sunfire Aegis",     Cost = 2700, BonusHp = 450 },
                new Item { Name = "Thornmail",         Cost = 2700, BonusHp = 350 },
                new Item { Name = "Trinity Force",     Cost = 3333, BonusHp = 300 },
                new Item { Name = "Infinity Edge",     Cost = 3400, BonusHp = 0   },
                new Item { Name = "Rabadon's Hat",     Cost = 3600, BonusHp = 0   },
                new Item { Name = "Black Cleaver",     Cost = 3000, BonusHp = 400 },
                new Item { Name = "Randuin's Omen",    Cost = 2700, BonusHp = 400 },
                new Item { Name = "Spirit Visage",     Cost = 2900, BonusHp = 450 }
            };
        }

        // ------------------------------------------------------------------
        // Champion betöltés a mappából
        //   imgs\champelk\42px-Aatrox_OriginalSquare.jpg
        //   imgs\abilities\Aatrox_Q.png  (W, E, R ugyanígy)
        // ------------------------------------------------------------------

        private List<Champion> LoadChampions()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string iconDir = Path.Combine(baseDir, "imgs", "champelk");
            string abilDir = Path.Combine(baseDir, "imgs", "abilities");
            string[] keys = { "Q", "W", "E", "R" };
            var list = new List<Champion>();

            if (!Directory.Exists(iconDir)) return list;

            foreach (string file in Directory.GetFiles(iconDir, "*.jpg"))
            {
                // "42px-Dr._Mundo_OriginalSquare" -> "Dr._Mundo"
                string key = Path.GetFileNameWithoutExtension(file)
                                 .Replace("42px-", "")
                                 .Replace("_OriginalSquare", "");

                var c = new Champion
                {
                    Name = key.Replace("_", " "),
                    IconPath = file
                };

                for (int i = 0; i < 4; i++)
                    c.AbilityPaths[i] = Path.Combine(abilDir, key + "_" + keys[i] + ".png");

                list.Add(c);
            }
            return list;
        }

        // Image.FromFile zárolja a fájlt, ezért másolatot adunk vissza
        private Image LoadImage(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;

            using (var img = Image.FromFile(path))
            {
                return new Bitmap(img);
            }
        }
    }

    // ----------------------------------------------------------------------
    // Modellek
    // ----------------------------------------------------------------------

    public class Item
    {
        public string Name { get; set; }
        public int Cost { get; set; }
        public int BonusHp { get; set; }
    }

    public class Champion
    {
        public string Name { get; set; }
        public string IconPath { get; set; }
        public string[] AbilityPaths { get; set; } = new string[4];   // Q, W, E, R
    }

    public class Player
    {
        public string Name { get; set; }
        public int Team { get; set; }              // 0 = kék, 1 = piros
        public Champion Champ { get; set; }
        public int BaseHp { get; set; }
        public int Level { get; set; }
        public int Gold { get; set; }
        public int Kills { get; set; }
        public List<Item> Items { get; set; } = new List<Item>();

        // base hp + item hp stat
        public int TotalHp
        {
            get { return BaseHp + Items.Sum(i => i.BonusHp); }
        }
    }
}