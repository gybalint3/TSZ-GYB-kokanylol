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
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;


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
        private List<Item> legendaryPool = new List<Item>();
        private List<Item> bootsPool = new List<Item>();
        private List<Item> starterPool = new List<Item>();

        // Futásidőben létrehozott vezérlők (nem kell a designerben felvenni)
        private PictureBox[] itemBoxes = new PictureBox[6];
        private ToolTip itemTip = new ToolTip();
        private Dictionary<string, Image> imgCache = new Dictionary<string, Image>();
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
            BuildTabs();
            ApplyModernTheme();

            // Dropdown feltöltése a tömbből (InitializeComponent UTÁN)
            comboBox1.Items.AddRange(playernames);
            comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;

            // a designerben nincs bekötve az esemény, ezért itt kötjük be (kétszeres bekötés ellen előbb levesszük)
            comboBox1.SelectedIndexChanged -= comboBox1_SelectedIndexChanged;
            comboBox1.SelectedIndexChanged += comboBox1_SelectedIndexChanged;

            comboBox1.SelectedIndex = 0;

            ShowTab(panel2);   // induláskor a Játékos Adatok fül aktív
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

        // Egységes, kártya-alapú megjelenés az összes jobb oldali nézethez.
        // A kártyák csak háttérelemek: a meglévő vezérlők és funkciók változatlanok maradnak.
        private static readonly Color PageColor = Color.FromArgb(18, 24, 38);
        private static readonly Color CardColor = Color.FromArgb(30, 39, 58);
        private static readonly Color CardAltColor = Color.FromArgb(37, 48, 70);
        private static readonly Color AccentColor = Color.FromArgb(0, 220, 255);
        private static readonly Color MutedTextColor = Color.FromArgb(178, 194, 220);

        private void ApplyModernTheme()
        {
            BackColor = PageColor;
            panel1.BackColor = Color.FromArgb(23, 30, 46);

            foreach (Panel page in new[] { panel2, panelChampion, panelItems, panelRanglista })
            {
                page.BackColor = PageColor;
                page.Padding = new Padding(18);
            }

            StyleCombo(comboBox1);
            StyleCombo(cmbRank);
            StyleTopPicker(panelRanglista, cmbRank, "Rendezés:");

            // Játékos-adatlap: fejléc, hős-kártya, stat-kártya és felszerelés-sáv.
            AddHeading(panel2, "JÁTÉKOS ADATLAP", "Válassz játékost, és nézd meg az aktuális összeállítását.");
            AddCard(panel2, new Rectangle(24, 116, 788, 218));
            AddCard(panel2, new Rectangle(24, 350, 788, 142));
            panel2.Controls.SetChildIndex(label1, 0);
            label1.Location = new Point(34, 72);
            label1.ForeColor = MutedTextColor;
            label1.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            comboBox1.Location = new Point(160, 68);
            comboBox1.Size = new Size(250, 28);
            pictureBox1.Location = new Point(52, 142);
            pictureBox1.Size = new Size(142, 142);
            labelPlayer.Location = new Point(220, 143);
            labelPlayer.Font = new Font("Segoe UI", 20f, FontStyle.Bold);
            labelPlayer.ForeColor = AccentColor;
            labelChampNev.Location = new Point(220, 195);
            labelSzint.Location = new Point(220, 230);
            labelKillek.Location = new Point(380, 230);
            labelHP.Location = new Point(520, 230);
            foreach (Label label in new[] { labelChampNev, labelSzint, labelKillek, labelHP })
            {
                label.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
                label.ForeColor = MutedTextColor;
            }
            statsLabel.Location = new Point(52, 370);
            statsLabel.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            statsLabel.ForeColor = MutedTextColor;
            for (int i = 0; i < itemBoxes.Length; i++)
            {
                itemBoxes[i].Location = new Point(440 + i * 56, 370);
                itemBoxes[i].Size = new Size(48, 48);
            }

            // Champion-nézet.
            AddHeading(panelChampion, "CHAMPION PROFIL", "Képességek, idézői varázslatok és rúna egy helyen.");
            AddCard(panelChampion, new Rectangle(24, 116, 788, 90));
            AddCard(panelChampion, new Rectangle(24, 218, 520, 130));
            AddCard(panelChampion, new Rectangle(24, 360, 520, 126));
            champBigIcon.BackColor = CardAltColor;
            foreach (PictureBox pb in champAbilityBoxes.Concat(summonerBoxes).Concat(new[] { runeBox })) pb.BackColor = CardAltColor;

            // Itemek és ranglista.
            AddHeading(panelItems, "FELSZERELÉS", "A kiválasztott játékos hat tárgyhelye és összesített statjai.");
            AddCard(panelItems, new Rectangle(24, 116, 788, 88));
            AddCard(panelItems, new Rectangle(24, 218, 788, 268));
            foreach (PictureBox pb in itemBigBoxes) pb.BackColor = CardAltColor;

            AddHeading(panelRanglista, "RANGLISTA", "Rendezd a játékosokat szint, kill vagy gold alapján.");
            AddCard(panelRanglista, new Rectangle(24, 116, 788, 370));
            lvRank.OwnerDraw = true;
            lvRank.DrawColumnHeader += DrawRankHeader;
            lvRank.DrawItem += (s, e) => { };
            lvRank.DrawSubItem += (s, e) =>
            {
                e.Graphics.FillRectangle(new SolidBrush(e.ItemIndex % 2 == 0 ? CardColor : CardAltColor), e.Bounds);
                TextRenderer.DrawText(e.Graphics, e.SubItem.Text, lvRank.Font, e.Bounds, e.Item.ForeColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            };
        }

        private void StyleCombo(ComboBox combo)
        {
            combo.BackColor = CardAltColor;
            combo.ForeColor = Color.White;
            combo.FlatStyle = FlatStyle.Flat;
            combo.Font = new Font("Segoe UI", 10f, FontStyle.Regular);
        }

        private void StyleTopPicker(Panel parent, ComboBox combo, string caption)
        {
            combo.Location = new Point(155, 68);
            combo.Size = new Size(230, 28);
            foreach (Control control in parent.Controls)
            {
                Label label = control as Label;
                if (label != null && label.Text == caption)
                {
                    label.Location = new Point(32, 72);
                    label.ForeColor = MutedTextColor;
                    label.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
                    break;
                }
            }
        }

        private void AddHeading(Panel parent, string title, string subtitle)
        {
            MakeLabel(parent, title, 28, 17, 17f, FontStyle.Bold, AccentColor);
            MakeLabel(parent, subtitle, 30, 49, 9.5f, FontStyle.Regular, MutedTextColor);
        }

        private void AddCard(Panel parent, Rectangle bounds)
        {
            var card = new RoundedPanel
            {
                BackColor = CardColor,
                Location = bounds.Location,
                Size = bounds.Size,
                CornerRadius = 14
            };
            parent.Controls.Add(card);
            card.SendToBack();
        }

        private void DrawRankHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            e.Graphics.FillRectangle(new SolidBrush(AccentColor), e.Bounds);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, new Font("Segoe UI", 9.5f, FontStyle.Bold), e.Bounds,
                PageColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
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
            // ami nem kapott külön label-t: csapat, gold, itemek
            statsLabel.Text =
                "Csapat: " + (p.Team == 0 ? "Kék" : "Piros") + Environment.NewLine +
                "Gold: " + p.Gold + Environment.NewLine +
                "Itemek (" + p.Items.Count + "/6)";

            for (int i = 0; i < 6; i++)
            {
                if (i < p.Items.Count)
                {
                    itemBoxes[i].Image = LoadImage(p.Items[i].IconPath);
                    itemTip.SetToolTip(itemBoxes[i], p.Items[i].Name + ": " + StatFormat.Format(p.Items[i].Stats, p.Items[i].Special, ", "));
                }
                else
                {
                    itemBoxes[i].Image = null;
                    itemTip.SetToolTip(itemBoxes[i], "");
                }
            }
        }

        // ------------------------------------------------------------------
        // Fülek: Champion, Items, Ranglista (kódból épülnek, a designert nem érintik)
        // Mindegyik fül tetején legördülő menü van, ugyanúgy, mint a Játékos Adatok fülön.
        // ------------------------------------------------------------------

        private Panel panelChampion, panelItems, panelRanglista;
        private Image placeholderImg;

        // Champion fül
        private PictureBox champBigIcon;
        private Label lblChampName, lblChampOwner, lblChampInfo;
        private PictureBox[] champAbilityBoxes = new PictureBox[4];
        private Label[] champAbilityLabels = new Label[4];
        private PictureBox[] summonerBoxes = new PictureBox[2];
        private Label[] summonerLabels = new Label[2];
        private PictureBox runeBox;
        private Label runeLabel;

        // Items fül
        private Label lblItemSummary;
        private PictureBox[] itemBigBoxes = new PictureBox[6];
        private Label[] itemBigNames = new Label[6];
        private Label[] itemBigInfo = new Label[6];

        // Ranglista fül
        private ComboBox cmbRank;
        private ListView lvRank;

        private static Color TeamColor(int team)
        {
            return team == 0 ? Color.DeepSkyBlue : Color.Tomato;
        }

        private static string TeamName(int team)
        {
            return team == 0 ? "Kék" : "Piros";
        }

        private Label MakeLabel(Control parent, string text, int x, int y, float size, FontStyle style, Color color)
        {
            var l = new Label
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                BackColor = Color.Transparent,
                ForeColor = color,
                Font = new Font("Segoe UI", size, style)
            };
            parent.Controls.Add(l);
            return l;
        }

        private PictureBox MakeIconBox(Control parent, int x, int y, int size)
        {
            var pb = new PictureBox
            {
                Location = new Point(x, y),
                Size = new Size(size, size),
                SizeMode = PictureBoxSizeMode.StretchImage,
                BackColor = Color.FromArgb(40, 255, 255, 255)
            };
            parent.Controls.Add(pb);
            return pb;
        }

        // "Címke + legördülő" sor a panel tetején
        private ComboBox MakeTopCombo(Panel parent, string caption, string[] items)
        {
            MakeLabel(parent, caption, 33, 20, 12f, FontStyle.Bold, Color.Cyan);
            var cb = new ComboBox
            {
                Location = new Point(150, 19),
                Size = new Size(220, 24),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Microsoft Sans Serif", 9.75f)
            };
            cb.Items.AddRange(items);
            parent.Controls.Add(cb);
            return cb;
        }

        // ---------------- Helytartó és ikonok ----------------

        // Képesség helytartók: imgs\abilty_placeholders\
        //   passive.jpg, rank_0..rank_5.jpg (Q/W/E szintje szerint), ult_rank_0..ult_rank_3.jpg (R szintje szerint)
        private string FindPlaceholderDir()
        {
            return FindFolder("abilty_placeholders") ?? FindFolder("ability_placeholders");
        }

        private Image LoadFromDir(string dir, string baseName)
        {
            string[] exts = { ".jpg", ".png", ".jpeg" };
            foreach (string ext in exts)
            {
                string path = Path.Combine(dir, baseName + ext);
                if (File.Exists(path)) return LoadImage(path);
            }
            return null;
        }

        // Q/W/E (index 0-2): rank_<szint>, R (index 3): ult_rank_<szint>
        private Image GetAbilityPlaceholder(int abilityIndex, int level)
        {
            string dir = FindPlaceholderDir();
            if (dir != null)
            {
                string name = abilityIndex == 3
                    ? "ult_rank_" + Math.Min(level, 3)
                    : "rank_" + Math.Min(level, 5);
                Image img = LoadFromDir(dir, name);
                if (img != null) return Trimmed(img);
            }
            return DrawnPlaceholder();
        }

        // Rúnához és summoner spellekhez (amíg nincs saját ikonjuk): passive.jpg
        private Image GetGenericPlaceholder()
        {
            string dir = FindPlaceholderDir();
            if (dir != null)
            {
                Image img = LoadFromDir(dir, "passive");
                if (img != null) return Trimmed(img);
            }
            return DrawnPlaceholder();
        }

        // Végső tartalék (pl. item ikon nélkül): kódból rajzolt "?" négyzet
        private Image DrawnPlaceholder()
        {
            if (placeholderImg != null) return placeholderImg;

            var bmp = new Bitmap(64, 64);
            using (Graphics g = Graphics.FromImage(bmp))
            using (var f = new Font("Segoe UI", 28f, FontStyle.Bold))
            using (var br = new SolidBrush(Color.Cyan))
            {
                g.Clear(Color.FromArgb(55, 62, 85));
                var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("?", f, br, new RectangleF(0, 0, 64, 64), fmt);
            }
            placeholderImg = bmp;
            return placeholderImg;
        }

        // ---------------- Summoner spell és rúna ikonok ----------------

        private string lastIconPath;   // a legutóbb megtalált ikon (a tooltipben látszik, hibakereséshez)

        private static string Norm(string s)
        {
            return new string(s.ToLower().Where(char.IsLetterOrDigit).ToArray());
        }

        // Az összes "imgs" mappa a program mappájától felfelé a projektig
        // (pl. bin\Debug\imgs és a projekt saját imgs mappája is)
        private List<string> CandidateImgRoots()
        {
            var roots = new List<string>();
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            for (int i = 0; i < 6 && !string.IsNullOrEmpty(dir); i++)
            {
                string a = Path.Combine(dir, "imgs");
                if (Directory.Exists(a)) roots.Add(a);

                DirectoryInfo parent = Directory.GetParent(dir);
                dir = parent == null ? null : parent.FullName;
            }
            return roots;
        }

        // Három lépésben keres az imgs mappákban és az összes almappájában (a mappa neve nem számít):
        //  1) olyan mappában, aminek a neve tartalmazza a szót (rune / summoner / spell),
        //  2) bárhol olyan fájl, aminek a neve tartalmazza a nevet ÉS a szót (pl. "52px-Aftershock_rune.jpg"),
        //  3) bárhol olyan fájl, aminek a neve pontosan a név (pl. "Flash.jpg").
        private Image LoadNamedIcon(string[] hints, string name)
        {
            lastIconPath = null;
            string key = Norm(name);
            List<string> roots = CandidateImgRoots();

            for (int pass = 1; pass <= 3; pass++)
            {
                foreach (string root in roots)
                {
                    var dirs = new List<string> { root };
                    dirs.AddRange(Directory.GetDirectories(root, "*", SearchOption.AllDirectories));

                    foreach (string dir in dirs)
                    {
                        string folder = Path.GetFileName(dir).ToLower();
                        if (pass == 1 && !hints.Any(h => folder.Contains(h))) continue;

                        string best = null;
                        foreach (string f in Directory.GetFiles(dir))
                        {
                            string ext = Path.GetExtension(f).ToLower();
                            if (ext != ".png" && ext != ".jpg" && ext != ".jpeg") continue;

                            string fn = Norm(Path.GetFileNameWithoutExtension(f));
                            if (pass == 1)
                            {
                                if (fn == key) { best = f; break; }
                                if (best == null && fn.Contains(key)) best = f;
                            }
                            else if (pass == 2)
                            {
                                if (fn.Contains(key) && hints.Any(h => fn.Contains(h))) { best = f; break; }
                            }
                            else if (fn == key) { best = f; break; }
                        }

                        if (best != null)
                        {
                            Image img = LoadImage(best);
                            if (img != null) { lastIconPath = best; return img; }
                        }
                    }
                }
            }
            return null;
        }

        private Image GetSummonerIcon(string name)
        {
            return LoadNamedIcon(new[] { "summoner", "spell" }, name) ?? GetGenericPlaceholder();
        }

        private Image GetRuneIcon(string name)
        {
            return LoadNamedIcon(new[] { "rune" }, name) ?? GetGenericPlaceholder();
        }

        // ---------------- Fülek kezelése ----------------

        private void BuildTabs()
        {
            panelChampion = NewTabPanel();
            panelItems = NewTabPanel();
            panelRanglista = NewTabPanel();

            BuildChampionTab();
            BuildItemsTab();
            BuildRanglistaTab();

            // Ha a designerben már be vannak kötve (dupla kattintás a gombra), nem fut le kétszer:
            // előbb levesszük, aztán rákötjük.
            button_jatekosadatok.Click -= button_jatekosadatok_Click;
            button_jatekosadatok.Click += button_jatekosadatok_Click;
            button_champ.Click -= button_champ_Click;
            button_champ.Click += button_champ_Click;
            button_items.Click -= button_items_Click;
            button_items.Click += button_items_Click;
            button_ranglista.Click -= button_ranglista_Click;
            button_ranglista.Click += button_ranglista_Click;
        }

        // Ezeknek a neveknek egyezniük kell azzal, amit a Form1.Designer.cs használ
        private void button_jatekosadatok_Click(object sender, EventArgs e) { ShowTab(panel2); }
        private void button_champ_Click(object sender, EventArgs e) { ShowTab(panelChampion); }
        private void button_items_Click(object sender, EventArgs e) { ShowTab(panelItems); }
        private void button_ranglista_Click(object sender, EventArgs e) { ShowTab(panelRanglista); }

        // Ugyanott és akkora, mint a Játékos Adatok panel (panel2)
        private Panel NewTabPanel()
        {
            var pnl = new Panel
            {
                BackColor = panel2.BackColor,
                Location = panel2.Location,
                Size = panel2.Size,
                Visible = false
            };
            this.Controls.Add(pnl);
            return pnl;
        }

        private void ShowTab(Panel active)
        {
            panel2.Visible = (active == panel2);
            panelChampion.Visible = (active == panelChampion);
            panelItems.Visible = (active == panelItems);
            panelRanglista.Visible = (active == panelRanglista);

            // az aktív fül gombja világosabb
            Button activeBtn =
                active == panelChampion ? button_champ :
                active == panelItems ? button_items :
                active == panelRanglista ? button_ranglista : button_jatekosadatok;

            Button[] tabButtons = { button_jatekosadatok, button_champ, button_items, button_ranglista };
            foreach (Button b in tabButtons)
                b.BackColor = (b == activeBtn) ? Color.FromArgb(85, 100, 140) : Color.FromArgb(52, 59, 80);

            if (active == panelChampion) RefreshChampionTab();
            else if (active == panelItems) RefreshItemsTab();
            else if (active == panelRanglista) RefreshRanglistaTab();
        }

        // ---------------- Champion fül ----------------

        private void BuildChampionTab()
        {
            champBigIcon = new PictureBox
            {
                Location = new Point(33, 65),
                Size = new Size(128, 128),
                SizeMode = PictureBoxSizeMode.StretchImage,
                BackColor = Color.Transparent
            };
            panelChampion.Controls.Add(champBigIcon);

            lblChampName = MakeLabel(panelChampion, "", 180, 70, 20f, FontStyle.Bold, Color.Cyan);
            lblChampOwner = MakeLabel(panelChampion, "", 180, 120, 12f, FontStyle.Regular, Color.White);
            lblChampInfo = MakeLabel(panelChampion, "", 180, 150, 12f, FontStyle.Regular, Color.White);

            MakeLabel(panelChampion, "Képességek", 33, 210, 11f, FontStyle.Bold, Color.LightGray);
            for (int i = 0; i < 4; i++)
            {
                champAbilityBoxes[i] = MakeIconBox(panelChampion, 33 + i * 120, 238, 80);
                champAbilityBoxes[i].SizeMode = PictureBoxSizeMode.Zoom;
                champAbilityLabels[i] = MakeLabel(panelChampion, "", 33 + i * 120, 322, 11f, FontStyle.Bold, Color.White);
            }

            MakeLabel(panelChampion, "Summoner spellek", 33, 365, 11f, FontStyle.Bold, Color.LightGray);
            for (int i = 0; i < 2; i++)
            {
                summonerBoxes[i] = MakeIconBox(panelChampion, 33 + i * 100, 392, 64);
                summonerLabels[i] = MakeLabel(panelChampion, "", 33 + i * 100, 460, 10f, FontStyle.Bold, Color.Gold);
            }

            MakeLabel(panelChampion, "Rúna", 300, 365, 11f, FontStyle.Bold, Color.LightGray);
            runeBox = MakeIconBox(panelChampion, 300, 392, 64);
            runeLabel = MakeLabel(panelChampion, "", 300, 460, 10f, FontStyle.Bold, Color.Orchid);
        }

        private void RefreshChampionTab()
        {
            if (players == null || players.Count == 0) return;
            RefreshChampionDetail();
        }

        private void RefreshChampionDetail()
        {
            int idx = comboBox1.SelectedIndex;
            if (players == null || idx < 0 || idx >= players.Count) return;

            Player p = players[idx];
            string[] keys = { "Q", "W", "E", "R" };

            champBigIcon.Image = LoadImage(p.Champ.IconPath);
            lblChampName.Text = p.Champ.Name;
            lblChampOwner.Text = "Játékos: " + p.Name + " (" + TeamName(p.Team) + " csapat)";
            lblChampInfo.Text = "Szint: " + p.Level + "     Kill: " + p.Kills;

            for (int i = 0; i < 4; i++)
            {
                champAbilityBoxes[i].Image = Trimmed(LoadImage(p.Champ.AbilityPaths[i])) ?? GetAbilityPlaceholder(i, p.AbilityLevels[i]);
                champAbilityLabels[i].Text = keys[i] + "  |  Lv " + p.AbilityLevels[i];
            }

            string[] spells = { p.Summoner1, p.Summoner2 };
            for (int i = 0; i < 2; i++)
            {
                summonerBoxes[i].Image = GetSummonerIcon(spells[i]);
                summonerLabels[i].Text = spells[i];
                itemTip.SetToolTip(summonerBoxes[i], spells[i] + Environment.NewLine + (lastIconPath ?? "nincs ilyen ikon fájl"));
            }

            runeBox.Image = GetRuneIcon(p.Rune);
            runeLabel.Text = p.Rune;
            itemTip.SetToolTip(runeBox, p.Rune + Environment.NewLine + (lastIconPath ?? "nincs ilyen ikon fájl"));
        }

        // ---------------- Items fül ----------------

        private Label lblItemTotals;

        private void BuildItemsTab()
        {
            lblItemSummary = MakeLabel(panelItems, "", 33, 65, 12f, FontStyle.Bold, Color.White);

            lblItemTotals = MakeLabel(panelItems, "", 33, 92, 10f, FontStyle.Regular, Color.LightGreen);
            lblItemTotals.MaximumSize = new Size(770, 0);

            for (int i = 0; i < 6; i++)
            {
                int x = 33 + i * 130;
                itemBigBoxes[i] = MakeIconBox(panelItems, x, 160, 96);

                itemBigNames[i] = new Label
                {
                    Location = new Point(x, 262),
                    Size = new Size(124, 40),
                    BackColor = Color.Transparent,
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
                };
                panelItems.Controls.Add(itemBigNames[i]);

                itemBigInfo[i] = new Label
                {
                    Location = new Point(x, 306),
                    Size = new Size(124, 150),
                    BackColor = Color.Transparent,
                    ForeColor = Color.LightGreen,
                    Font = new Font("Segoe UI", 9f)
                };
                panelItems.Controls.Add(itemBigInfo[i]);
            }
        }

        private void RefreshItemsTab()
        {
            if (players == null || players.Count == 0) return;
            RefreshItemsDetail();
        }

        private void RefreshItemsDetail()
        {
            int idx = comboBox1.SelectedIndex;
            if (players == null || idx < 0 || idx >= players.Count) return;

            Player p = players[idx];
            int itemHp = p.Items.Sum(it => it.BonusHp);

            lblItemSummary.Text = "Gold: " + p.Gold + "      Item HP: +" + itemHp + "      Összes HP: " + p.TotalHp
                                  + "      Itemek: " + p.Items.Count + "/6";

            lblItemTotals.Text = p.Items.Count == 0
                ? "Nincs item."
                : "Itemek összesen: " + StatFormat.Format(StatFormat.Sum(p.Items), null, ", ");

            for (int i = 0; i < 6; i++)
            {
                if (i < p.Items.Count)
                {
                    Item it = p.Items[i];
                    itemBigBoxes[i].Image = LoadImage(it.IconPath) ?? DrawnPlaceholder();
                    itemBigNames[i].Text = it.Name;
                    itemBigInfo[i].Text = it.HasWikiStats
                        ? StatFormat.Format(it.Stats, it.Special, Environment.NewLine)
                        : "(nincs wiki adat)" + Environment.NewLine + "+" + it.BonusHp + " HP";
                    itemTip.SetToolTip(itemBigBoxes[i], it.Name + (it.Cost > 0 ? " (" + it.Cost + " gold)" : ""));
                }
                else
                {
                    itemBigBoxes[i].Image = null;
                    itemBigNames[i].Text = "";
                    itemBigInfo[i].Text = "";
                    itemTip.SetToolTip(itemBigBoxes[i], "");
                }
            }
        }

        // ---------------- Ranglista fül ----------------

        private void BuildRanglistaTab()
        {
            cmbRank = MakeTopCombo(panelRanglista, "Rendezés:", new string[] { "Szint", "Kill", "Gold" });
            cmbRank.SelectedIndex = 0;
            cmbRank.SelectedIndexChanged += (s, e) => RefreshRanglistaTab();

            lvRank = new ListView
            {
                Location = new Point(20, 130),
                Size = new Size(795, 355),
                View = View.Details,
                FullRowSelect = true,
                HeaderStyle = ColumnHeaderStyle.Nonclickable,
                BackColor = Color.FromArgb(40, 48, 68),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 11f)
            };
            lvRank.Columns.Add("#", 50);
            lvRank.Columns.Add("Játékos", 230);
            lvRank.Columns.Add("Champion", 160);
            lvRank.Columns.Add("Csapat", 90);
            lvRank.Columns.Add("Szint", 80);
            lvRank.Columns.Add("Kill", 80);
            lvRank.Columns.Add("Gold", 90);
            panelRanglista.Controls.Add(lvRank);
        }

        // A legördülőben választott szempont az elsődleges, utána a másik kettő dönt
        private void RefreshRanglistaTab()
        {
            if (players == null) return;

            IOrderedEnumerable<Player> q;
            switch (cmbRank.SelectedIndex)
            {
                case 1:
                    q = players.OrderByDescending(p => p.Kills).ThenByDescending(p => p.Level).ThenByDescending(p => p.Gold);
                    break;
                case 2:
                    q = players.OrderByDescending(p => p.Gold).ThenByDescending(p => p.Level).ThenByDescending(p => p.Kills);
                    break;
                default:
                    q = players.OrderByDescending(p => p.Level).ThenByDescending(p => p.Kills).ThenByDescending(p => p.Gold);
                    break;
            }
            var sorted = q.ToList();

            lvRank.Items.Clear();
            for (int i = 0; i < sorted.Count; i++)
            {
                Player p = sorted[i];
                var row = new ListViewItem(new string[]
                {
                    (i + 1).ToString(),
                    p.Name,
                    p.Champ.Name,
                    TeamName(p.Team),
                    p.Level.ToString(),
                    p.Kills.ToString(),
                    p.Gold.ToString()
                });
                row.ForeColor = TeamColor(p.Team);
                lvRank.Items.Add(row);
            }
        }

        private void button_kilepes_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        // ------------------------------------------------------------------
        // Adatgenerálás
        // ------------------------------------------------------------------

        private static readonly string[] SummonerSpells =
            { "Flash", "Ignite", "Heal", "Barrier", "Teleport", "Exhaust", "Cleanse", "Ghost", "Smite" };

        private static readonly string[] Runes =
            { "Electrocute", "Conqueror", "Press the Attack", "Phase Rush", "Arcane Comet", "Fleet Footwork",
              "Grasp of the Undying", "Aftershock", "Glacial Augment", "First Strike", "Lethal Tempo", "Summon Aery" };

        // Képességpontok: szintenként 1 pont, Q/W/E max 5 (szint/2 felfelé kerekítve a korlát),
        // R max 3 és csak 6., 11., 16. szinttől
        private int[] GenerateAbilityLevels(int level)
        {
            int[] lv = new int[4];
            int basicCap = Math.Min(5, (level + 1) / 2);
            int rCap = level >= 16 ? 3 : level >= 11 ? 2 : level >= 6 ? 1 : 0;

            for (int point = 0; point < level; point++)
            {
                var open = new List<int>();
                for (int i = 0; i < 3; i++) if (lv[i] < basicCap) open.Add(i);
                if (lv[3] < rCap) open.Add(3);
                if (open.Count == 0) break;

                lv[open[rnd.Next(open.Count)]]++;
            }
            return lv;
        }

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

                // summoner spellek, rúna, képességszintek
                p.Summoner1 = SummonerSpells[rnd.Next(SummonerSpells.Length)];
                do { p.Summoner2 = SummonerSpells[rnd.Next(SummonerSpells.Length)]; }
                while (p.Summoner2 == p.Summoner1);
                p.Rune = Runes[rnd.Next(Runes.Length)];
                p.AbilityLevels = GenerateAbilityLevels(level);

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

        // ------------------------------------------------------------------
        // Item statok a LoL wikiből (Module:ItemData/data)
        // Első indításkor letölti, utána a wiki_itemdata.lua.txt fájlból (a program mappájában) olvassa.
        // Ha nincs internet, ezt a fájlt kézzel is bemásolhatod (lásd a válaszban).
        // ------------------------------------------------------------------

        private Dictionary<string, WikiItem> wikiData;

        private static readonly Dictionary<string, string> StarterAliases = new Dictionary<string, string>
        {
            { "dblade", "Doran's Blade" },
            { "dbow", "Doran's Bow" },
            { "dhelm", "Doran's Helm" },
            { "dring", "Doran's Ring" },
            { "dshield", "Doran's Shield" }
        };

        private static string GetWikiSource()
        {
            string cache = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wiki_itemdata.lua.txt");
            try
            {
                if (File.Exists(cache))
                {
                    string cached = File.ReadAllText(cache, Encoding.UTF8);
                    if (cached.Contains("[\"stats\"]")) return cached;
                }
            }
            catch (Exception) { }

            string[] urls =
            {
                "https://wiki.leagueoflegends.com/en-us/Module:ItemData/data?action=raw",
                "https://wiki.leagueoflegends.com/en-us/index.php?title=Module:ItemData/data&action=raw"
            };

            foreach (string url in urls)
            {
                try
                {
                    ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;   // TLS 1.2
                    var req = (HttpWebRequest)WebRequest.Create(url);
                    req.UserAgent = "LoLDraftHomework/1.0 (school project)";
                    req.Timeout = 8000;

                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    {
                        string txt = sr.ReadToEnd();
                        if (txt.Contains("[\"stats\"]"))
                        {
                            try { File.WriteAllText(cache, txt, Encoding.UTF8); } catch (Exception) { }
                            return txt;
                        }
                    }
                }
                catch (Exception) { }
            }
            return null;
        }

        private void LoadWikiData()
        {
            string src = GetWikiSource();
            wikiData = src == null ? null : WikiItemParser.Parse(src);
            if (wikiData != null && wikiData.Count == 0) wikiData = null;
        }

        private void ApplyWikiStats(Item it)
        {
            if (wikiData == null) return;

            string key = it.Name.Replace('\u2019', '\'').Trim();
            string alias;
            if (StarterAliases.TryGetValue(key.ToLower(), out alias)) key = alias;

            WikiItem w;
            if (!wikiData.TryGetValue(key, out w)) return;

            it.Name = key;
            it.HasWikiStats = true;
            it.Stats = w.Stats;
            it.Special = w.Spec;
            if (w.Cost > 0) it.Cost = w.Cost;

            double hp;
            it.BonusHp = w.Stats.TryGetValue("hp", out hp) ? (int)hp : 0;
        }

        // Ability képek: a szélről induló fekete háttér átlátszó lesz, a kép a tartalomra vágva (egyszer számoljuk)
        private Dictionary<Image, Image> trimCache = new Dictionary<Image, Image>();

        private Image Trimmed(Image src)
        {
            if (src == null) return null;

            Image result;
            if (trimCache.TryGetValue(src, out result)) return result;

            result = ImageTools.TrimDarkBackground(src, 45);
            trimCache[src] = result;
            return result;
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

            // valódi statok a wikiből (ha nincs adat egy itemhez, marad a korábbi "kókány" HP)
            LoadWikiData();
            foreach (Item it in legendaryPool.Concat(bootsPool).Concat(starterPool))
                ApplyWikiStats(it);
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

            Image cached;
            if (imgCache.TryGetValue(path, out cached)) return cached;   // egyszer töltjük be

            using (var img = Image.FromFile(path))
            {
                Image copy = new Bitmap(img);
                imgCache[path] = copy;
                return copy;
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
        public Dictionary<string, double> Stats { get; set; } = new Dictionary<string, double>();
        public string Special { get; set; }
        public bool HasWikiStats { get; set; }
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
        public string Summoner1 { get; set; }
        public string Summoner2 { get; set; }
        public string Rune { get; set; }
        public int[] AbilityLevels { get; set; } = new int[4];   // Q, W, E, R

        // base hp + item hp stat
        public int TotalHp
        {
            get { return BaseHp + Items.Sum(i => i.BonusHp); }
        }
    }

    // Egyszerű, újrahasznosítható háttérkártya a modern felülethez.
    public class RoundedPanel : Panel
    {
        public int CornerRadius { get; set; } = 12;

        public RoundedPanel()
        {
            DoubleBuffered = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = CreateRoundedPath(ClientRectangle, CornerRadius))
            using (SolidBrush brush = new SolidBrush(BackColor))
                e.Graphics.FillPath(brush, path);
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            Region = new Region(CreateRoundedPath(ClientRectangle, CornerRadius));
        }

        private static GraphicsPath CreateRoundedPath(Rectangle bounds, int radius)
        {
            int d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
            var path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // ----------------------------------------------------------------------
    // Segédosztályok: wiki item adat, stat formázás, képek vágása
    // ----------------------------------------------------------------------

    public class WikiItem
    {
        public Dictionary<string, double> Stats = new Dictionary<string, double>();
        public string Spec;
        public int Cost;
    }

    // A wiki "Module:ItemData/data" Lua forrásából kiolvassa az itemek statjait
    public static class WikiItemParser
    {
        private static readonly Regex ReItem = new Regex(@"^(?: {4}|\t)\[""(.+)""\]\s*=\s*\{\s*$");
        private static readonly Regex ReStatsOpen = new Regex(@"^\s*\[""stats""\]\s*=\s*\{\s*$");
        private static readonly Regex ReClose = new Regex(@"^\s*\},?\s*$");
        private static readonly Regex ReStat = new Regex(@"\[""(\w+)""\]\s*=\s*(-?\d+(?:\.\d+)?)\s*,?");
        private static readonly Regex ReSpec = new Regex(@"\[""spec\d?""\]\s*=\s*""(.*)""");
        private static readonly Regex ReBuy = new Regex(@"^\s*\[""buy""\]\s*=\s*(\d+)");

        public static Dictionary<string, WikiItem> Parse(string lua)
        {
            var map = new Dictionary<string, WikiItem>(StringComparer.OrdinalIgnoreCase);
            WikiItem cur = null;
            bool inStats = false;

            foreach (string raw in lua.Split('\n'))
            {
                string line = raw.TrimEnd('\r');

                Match m = ReItem.Match(line);
                if (m.Success)
                {
                    cur = new WikiItem();
                    map[m.Groups[1].Value] = cur;
                    inStats = false;
                    continue;
                }
                if (cur == null) continue;

                if (inStats)
                {
                    if (ReClose.IsMatch(line)) { inStats = false; continue; }

                    Match sp = ReSpec.Match(line);
                    if (sp.Success)
                    {
                        string s = Clean(sp.Groups[1].Value);
                        cur.Spec = string.IsNullOrEmpty(cur.Spec) ? s : cur.Spec + ", " + s;
                        continue;
                    }

                    Match st = ReStat.Match(line);
                    if (st.Success)
                        cur.Stats[st.Groups[1].Value] = double.Parse(st.Groups[2].Value, CultureInfo.InvariantCulture);
                    continue;
                }

                if (ReStatsOpen.IsMatch(line)) { inStats = true; continue; }

                Match b = ReBuy.Match(line);
                if (b.Success) cur.Cost = int.Parse(b.Groups[1].Value);
            }
            return map;
        }

        // wiki jelölések eltávolítása ({{adaptive|80}}, [[health]] ...)
        private static string Clean(string s)
        {
            s = Regex.Replace(s, @"\{\{adaptive\|([^}]*)\}\}", "$1 adaptive");
            s = Regex.Replace(s, @"\[\[(?:[^\]|]*\|)?([^\]]*)\]\]", "$1");
            s = Regex.Replace(s, @"\{\{[^}]*\}\}", "");
            return s.Trim();
        }
    }

    public static class StatFormat
    {
        private class Def
        {
            public string Key, Label, Suffix;
            public Def(string key, string label, string suffix) { Key = key; Label = label; Suffix = suffix; }
        }

        // a megjelenítés sorrendje
        private static readonly Def[] Defs =
        {
            new Def("hp", "Health", ""),
            new Def("mana", "Mana", ""),
            new Def("ad", "Attack Damage", ""),
            new Def("ap", "Ability Power", ""),
            new Def("armor", "Armor", ""),
            new Def("mr", "Magic Resist", ""),
            new Def("as", "Attack Speed", "%"),
            new Def("crit", "Crit Chance", "%"),
            new Def("ah", "Ability Haste", ""),
            new Def("lethality", "Lethality", ""),
            new Def("armpen", "Armor Pen", "%"),
            new Def("mpen", "Magic Pen", "%"),
            new Def("mpenflat", "Magic Pen", ""),
            new Def("lifesteal", "Life Steal", "%"),
            new Def("omnivamp", "Omnivamp", "%"),
            new Def("hsp", "Heal & Shield Power", "%"),
            new Def("tenacity", "Tenacity", "%"),
            new Def("ms", "Move Speed", "%"),
            new Def("msflat", "Move Speed", ""),
            new Def("hp5", "Base Health Regen", "%"),
            new Def("hp5flat", "Health Regen", ""),
            new Def("mp5", "Base Mana Regen", "%"),
            new Def("mp5flat", "Mana Regen", ""),
            new Def("gp10", "Gold per 10s", ""),
            new Def("cdr", "CDR", "%")
        };

        private static string Num(double v)
        {
            return v == Math.Floor(v)
                ? ((int)v).ToString(CultureInfo.InvariantCulture)
                : v.ToString("0.##", CultureInfo.InvariantCulture);
        }

        public static string Format(Dictionary<string, double> stats, string spec, string sep)
        {
            var parts = new List<string>();

            if (stats != null)
            {
                foreach (Def d in Defs)
                {
                    double v;
                    if (stats.TryGetValue(d.Key, out v) && Math.Abs(v) > 0.0001)
                        parts.Add("+" + Num(v) + d.Suffix + " " + d.Label);
                }
                foreach (KeyValuePair<string, double> kv in stats)
                {
                    string key = kv.Key;
                    if (!Defs.Any(d => d.Key == key))
                        parts.Add("+" + Num(kv.Value) + " " + key);
                }
            }
            if (!string.IsNullOrEmpty(spec)) parts.Add(spec);

            return parts.Count == 0 ? "-" : string.Join(sep, parts);
        }

        // több item statjainak összege
        public static Dictionary<string, double> Sum(IEnumerable<Item> items)
        {
            var total = new Dictionary<string, double>();
            foreach (Item it in items)
            {
                if (it.Stats == null) continue;
                foreach (KeyValuePair<string, double> kv in it.Stats)
                {
                    double cur;
                    total.TryGetValue(kv.Key, out cur);
                    total[kv.Key] = cur + kv.Value;
                }
            }
            return total;
        }
    }

    public static class ImageTools
    {
        // A kép szélével összefüggő sötét (fekete) hátteret átlátszóvá teszi, majd a képet a
        // látható tartalomra vágja. A nagy képeket előbb ~128 px-esre kicsinyíti.
        public static Bitmap TrimDarkBackground(Image src, int darkLimit)
        {
            int w = src.Width, h = src.Height;
            float scale = Math.Max(w, h) > 160 ? 128f / Math.Max(w, h) : 1f;
            int nw = Math.Max(1, (int)(w * scale));
            int nh = Math.Max(1, (int)(h * scale));

            var bmp = new Bitmap(nw, nh, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(src, 0, 0, nw, nh);
            }
            w = nw; h = nh;

            bool[] dark = new bool[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    dark[y * w + x] = c.A < 20 || (c.R + c.G + c.B) / 3 < darkLimit;
                }

            // kitöltés a széltől befelé: csak a szélhez kapcsolódó sötét terület a "háttér"
            bool[] bg = new bool[w * h];
            var stack = new Stack<int>();
            Action<int, int> push = (x, y) =>
            {
                int i = y * w + x;
                if (dark[i] && !bg[i]) { bg[i] = true; stack.Push(i); }
            };

            for (int x = 0; x < w; x++) { push(x, 0); push(x, h - 1); }
            for (int y = 0; y < h; y++) { push(0, y); push(w - 1, y); }

            while (stack.Count > 0)
            {
                int i = stack.Pop();
                int x = i % w, y = i / w;
                if (x > 0) push(x - 1, y);
                if (x < w - 1) push(x + 1, y);
                if (y > 0) push(x, y - 1);
                if (y < h - 1) push(x, y + 1);
            }

            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (bg[y * w + x])
                    {
                        bmp.SetPixel(x, y, Color.Transparent);
                    }
                    else
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            if (maxX < minX) return bmp;   // csupa sötét kép: nincs mit vágni

            return bmp.Clone(new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1), PixelFormat.Format32bppArgb);
        }
    }
}