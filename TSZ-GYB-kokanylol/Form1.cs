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
            "Dürüm Watkins Junior"
        };

        private static readonly Random rnd = new Random();

        private List<Player> players;
        private List<Champion> champions;
        private List<Item> legendaryPool = new List<Item>();
        private List<Item> bootsPool = new List<Item>();
        private List<Item> starterPool = new List<Item>();

        // Futásidőben létrehozott vezérlők (nem kell a designerben felvenni)
        private PictureBox[] abilityBoxes = new PictureBox[4];
        private PictureBox[] itemBoxes = new PictureBox[6];
        private ToolTip itemTip = new ToolTip();
        private Label statsLabel;

        public Form1()
        {
            InitializeComponent();

            string imagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "imgs", "lolhattér próba.webp");
            if (File.Exists(imagePath))
            {
                // a GDI+ nem tud webp-t olvasni, ezért védjük, hogy ne dobjon hibát
                try { this.BackgroundImage = Image.FromFile(imagePath); }
                catch (Exception) { }
            }

            // Adatok betöltése / generálása
            champions = LoadChampions();
            LoadItemPools();

            if (champions.Count < 5)
            {
                MessageBox.Show("Legalább 5 champion kép kell a champelk mappába!\n\nKeresés innen indult: " + AppDomain.CurrentDomain.BaseDirectory,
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

            // a designerben nincs bekötve az esemény, ezért itt kötjük be (kétszeres bekötés ellen előbb levesszük)
            comboBox1.SelectedIndexChanged -= comboBox1_SelectedIndexChanged;
            comboBox1.SelectedIndexChanged += comboBox1_SelectedIndexChanged;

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
        // (a pictureBox1 a champ ikon, a label-ek a designerben vannak)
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

            for (int i = 0; i < 6; i++)
            {
                itemBoxes[i] = new PictureBox
                {
                    Location = new Point(33 + i * 54, 300),
                    Size = new Size(48, 48),
                    SizeMode = PictureBoxSizeMode.StretchImage,
                    BackColor = Color.FromArgb(40, 255, 255, 255)
                };
                panel2.Controls.Add(itemBoxes[i]);
            }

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

            if (players == null || comboBox1.SelectedIndex >= players.Count) return;
            ShowPlayer(players[comboBox1.SelectedIndex]);
        }

        private void ShowPlayer(Player p)
        {
            labelPlayer.Text = "Játékos: " + p.Name;
            labelChampNev.Text = "Champion: " + p.Champ.Name;
            labelSzint.Text = "Szint: " + p.Level;
            labelHP.Text = "HP: " + p.TotalHp;
            labelKillek.Text = "Kill: " + p.Kills;

            pictureBox1.BackgroundImage = LoadImage(p.Champ.IconPath);
            for (int i = 0; i < 4; i++)
                abilityBoxes[i].Image = LoadImage(p.Champ.AbilityPaths[i]);

            // ami nem kapott külön label-t: csapat, gold, itemek
            string items = p.Items.Count == 0
                ? "-"
                : string.Join(", ", p.Items.Select(it => it.Name));

            statsLabel.Text =
                "Csapat: " + (p.Team == 0 ? "Kék" : "Piros") + Environment.NewLine +
                "Gold: " + p.Gold + Environment.NewLine +
                "Itemek (" + p.Items.Count + "/6)";

            for (int i = 0; i < 6; i++)
            {
                if (i < p.Items.Count)
                {
                    itemBoxes[i].Image = LoadImage(p.Items[i].IconPath);
                    itemTip.SetToolTip(itemBoxes[i], p.Items[i].Name + " (+" + p.Items[i].BonusHp + " HP)");
                }
                else
                {
                    itemBoxes[i].Image = null;
                    itemTip.SetToolTip(itemBoxes[i], "");
                }
            }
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
                p.Items = GenerateItems(p.Gold);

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

        private static bool IsImage(string f)
        {
            string e = Path.GetExtension(f).ToLower();
            return e == ".jpg" || e == ".jpeg" || e == ".png" || e == ".webp";
        }

        // Az items mappa: "items" néven, vagy az imgs-ben a starteritems mappa szülője
        private string FindItemsRoot()
        {
            string root = FindFolder("items");
            if (root != null) return root;

            string imgs = FindFolder("imgs");
            if (imgs == null) return null;

            string starter = Directory.GetDirectories(imgs, "starteritems", SearchOption.AllDirectories).FirstOrDefault();
            return starter == null ? null : Directory.GetParent(starter).FullName;
        }

        // Max 1 cipő, max 1 starter (egyik sem kötelező), a többi legendary item.
        // A darabszámot a gold adja (0-6), a cipő és a starter is beleszámít.
        private List<Item> GenerateItems(int gold)
        {
            int count = Math.Min(6, gold / 150);
            var items = new List<Item>();

            if (count > 0 && starterPool.Count > 0 && rnd.Next(3) == 0)
                items.Add(starterPool[rnd.Next(starterPool.Count)]);

            if (items.Count < count && bootsPool.Count > 0 && rnd.Next(2) == 0)
                items.Add(bootsPool[rnd.Next(bootsPool.Count)]);

            int rest = count - items.Count;
            items.AddRange(legendaryPool.OrderBy(_ => rnd.Next()).Take(rest));

            return items;
        }

        // Mappaszerkezet (az items gyökér = a starteritems szülője):
        //   starteritems\            -> starter itemek
        //   a "boot"/"cip" nevű mappa -> cipők
        //   a "lega" nevű mappa       -> legendary itemek (almappák: mage, tank, ...)
        private void LoadItemPools()
        {
            legendaryPool.Clear(); bootsPool.Clear(); starterPool.Clear();

            string root = FindItemsRoot();
            if (root != null)
            {
                foreach (string dir in Directory.GetDirectories(root))
                {
                    string folder = Path.GetFileName(dir).ToLower();

                    if (folder == "starteritems")
                        AddItems(dir, "starter", starterPool, SearchOption.TopDirectoryOnly);
                    else if (folder.Contains("boot") || folder.Contains("cip"))
                        AddItems(dir, "boots", bootsPool, SearchOption.AllDirectories);
                    else if (folder.StartsWith("lega"))
                    {
                        // almappánként: a mappa neve a kategória (mage, tank, ...)
                        foreach (string sub in Directory.GetDirectories(dir))
                            AddItems(sub, Path.GetFileName(sub).ToLower(), legendaryPool, SearchOption.AllDirectories);
                        AddItems(dir, "legendary", legendaryPool, SearchOption.TopDirectoryOnly);
                    }
                }
            }

            if (legendaryPool.Count < 6)
            {
                legendaryPool = CreateFallbackItems();   // tartalék, ha nincs meg a mappa
            }
        }

        private void AddItems(string dir, string category, List<Item> target, SearchOption option)
        {
            // ugyanazzal a névvel több formátum is lehet: jpg/png előnyben a webp-vel szemben
            var groups = Directory.GetFiles(dir, "*", option)
                .Where(f => IsImage(f))
                .GroupBy(f => Path.GetDirectoryName(f) + "|" + Path.GetFileNameWithoutExtension(f));

            foreach (var g in groups)
            {
                string file = g.FirstOrDefault(f => !f.EndsWith(".webp", StringComparison.OrdinalIgnoreCase)) ?? g.First();
                string name = Path.GetFileNameWithoutExtension(file)
                                  .Replace("40px-", "").Replace("_item", "").Replace("_", " ");

                int hp;
                if (category == "tank") hp = rnd.Next(350, 801);         // "kókány" hp
                else if (category == "boots") hp = 0;
                else if (category == "starter") hp = rnd.Next(0, 51);
                else hp = rnd.Next(0, 251);

                target.Add(new Item
                {
                    Name = name,
                    Category = category,
                    IconPath = file,
                    Cost = rnd.Next(300, 3601),
                    BonusHp = hp
                });
            }
        }

        private List<Item> CreateFallbackItems()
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

        // Megkeresi a mappát a futtatási könyvtárban, majd felfelé a projekt mappáig
        // (bin\Debug -> bin -> projekt), a "imgs\\név" és a "név" helyeken is
        private string FindFolder(string name)
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            for (int i = 0; i < 6 && !string.IsNullOrEmpty(dir); i++)
            {
                string a = Path.Combine(dir, "imgs", name);
                if (Directory.Exists(a)) return a;

                string b = Path.Combine(dir, name);
                if (Directory.Exists(b)) return b;

                DirectoryInfo parent = Directory.GetParent(dir);
                dir = parent == null ? null : parent.FullName;
            }
            return null;
        }

        private List<Champion> LoadChampions()
        {
            string iconDir = FindFolder("champelk");
            string abilDir = FindFolder("abilities") ?? "";
            string[] keys = { "Q", "W", "E", "R" };
            var list = new List<Champion>();

            if (iconDir == null) return list;

            var files = Directory.GetFiles(iconDir)
                .Where(f => f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                         || f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
                         || f.EndsWith(".png", StringComparison.OrdinalIgnoreCase));

            foreach (string file in files)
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

        // Image.FromFile zárolja a fájlt, ezért másolatot adunk vissza.
        // A GDI+ nem tud webp-t olvasni: ha van azonos nevű png, azt használjuk.
        private Image LoadImage(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;

            if (path.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
            {
                string png = Path.ChangeExtension(path, ".png");
                string jpg = Path.ChangeExtension(path, ".jpg");
                path = File.Exists(png) ? png : jpg;
            }

            if (!File.Exists(path)) return null;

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
        public string Category { get; set; }
        public string IconPath { get; set; }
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