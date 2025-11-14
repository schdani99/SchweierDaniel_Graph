using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.IO;
using System.Text.Json;





namespace GraphEditor
{
    public partial class GUI : Form
    {
        private enum Direction
        {
            None, // Nincs irány
            Forward, // Előre (Start -> End)
            Backward // Vissza (End -> Start)
        }

        private class Edge
        {
            public Vertex Start { get; set; }
            public Vertex End { get; set; }
            public bool IsDirected { get; set; } = false;
            public Direction Direction { get; set; } = Direction.None; // Irány tárolása
            public double Weight { get; set; } = 0;
            public int Index { get; set; }
        }



        private class Vertex
        {
            public Point Position { get; set; }
            public bool IsSelected { get; set; } = false;
            public int Index { get; set; }
            public bool IsOnPath { get; set; } = false;
        }


        private List<Edge> edges = new List<Edge>();
        private List<Vertex> vertexes = new List<Vertex>();
        private List<Vertex> selectednodes = new List<Vertex>();
        private Vertex selectedNode = null;
        private Edge selectedEdge = null;
        private Vertex draggingNode = null;
        private ContextMenuStrip contextMenu;
        private ContextMenuStrip contextMenuSelect;
        private ContextMenuStrip contextMenuEdge;
        private ToolStripMenuItem connectNodesItem;
        private ToolStripMenuItem removeDirection;
        private Bitmap backgroundBitmap;
        private Graphics bgGraphics;
        private bool dragging = false;
        private Dictionary<(Vertex, Vertex), (double, Direction)> adjacencyMatrix = new Dictionary<(Vertex, Vertex), (double, Direction)>();
        private List<Vertex> bfsPath = null; // Field to store the current BFS path
        private int currentPathIndex = -1; // Current index in the path animation
        private Timer pathAnimationTimer; // Timer for animating the path
        private TextBox consoleBox = new TextBox();
        private string lastSavedFilePath = null;
        private string autoSaveDir = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
    "GraphEditor");











        public GUI() //GUI
        {
            
            this.Icon = Properties.Resources.logo;
            this.FormBorderStyle = FormBorderStyle.FixedSingle; // Az ablak fix méretű lesz
            this.MaximizeBox = false; // A maximalizáló gomb kikapcsolása
            this.MinimizeBox = true;  // A minimalizáló gomb bekapcsolva maradhat (opcionális)

            InitializeComponent();
            InitializeContextMenu();
            InitializeContextMenuSelect();
            InitializeContextMenuEdge();
           



            InitializeDFSReadButton();
            InitializeBFSReadButton();
            InitializeDijkstraReadButton();
            InitializeBellmanFordReadButton();
            InitializeConsoleBox();
            InitializeMenuBar();

            UpdateNodeIndices();
            panelDrawArea.Paint += PanelDrawArea_Paint;
            panelDrawArea.MouseClick += PanelDrawArea_MouseClick;
            panelDrawArea.MouseDown += PanelDrawArea_MouseDown;
            panelDrawArea.MouseMove += PanelDrawArea_MouseMove;
            panelDrawArea.MouseUp += PanelDrawArea_MouseUp;
            


            this.MinimumSize = new Size(1100, 550);
            this.Text = "Graph Editor";
            // A panel dinamikus méretezése
            panelDrawArea.Dock = DockStyle.None;
            SetDoubleBuffered(panelDrawArea);

            this.Resize += Form1_Resize;
            this.KeyPreview = true;
            this.KeyDown += Form1_KeyDown;
           

            backgroundBitmap = new Bitmap(panelDrawArea.Width * 3, panelDrawArea.Height * 3); // Double the resolution
            bgGraphics = Graphics.FromImage(backgroundBitmap);

            Directory.CreateDirectory(autoSaveDir);





        }
        private void SetDoubleBuffered(Control control)
        {
            // Enable double buffering
            typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                           .SetValue(control, true, null);
        }

        // Az ablak konstruktorában
        private void InitializeConsoleBox()
        {
            // Létrehozunk egy új TextBox-ot


            // Beállítjuk, hogy több sorban lehessen írni
            consoleBox.Multiline = true;

            // Görgethetővé tesszük függőlegesen
            consoleBox.ScrollBars = ScrollBars.Vertical;

            // Beállítjuk a méretet
            consoleBox.Width = 283;
            consoleBox.Height = 300;

            // A TextBox jobb oldalra igazítása
            consoleBox.Dock = DockStyle.Right;

            // Ha szeretnéd, hogy ne lehessen szerkeszteni a szöveget
            consoleBox.ReadOnly = true;

            // Hozzáadjuk az ablakhoz
            this.Controls.Add(consoleBox);
        }


        private void InitializeMenuBar()
        {
            // Menücsík létrehozása
            MenuStrip menuStrip = new MenuStrip();

            // "Fájl" menü
            ToolStripMenuItem fileMenu = new ToolStripMenuItem("Fájl");

            // Almenüpontok
            ToolStripMenuItem loadGraphItem = new ToolStripMenuItem("Gráf betöltése...");
            loadGraphItem.Click += LoadGraph_Click;

            ToolStripMenuItem saveGraphItem = new ToolStripMenuItem("Gráf mentése");
            saveGraphItem.Click += SaveGraph_Click;

            ToolStripMenuItem saveAsGraphItem = new ToolStripMenuItem("Gráf mentése másként...");
            saveAsGraphItem.Click += SaveGraphAs_Click;

            // Menüpontok hozzáadása
            fileMenu.DropDownItems.Add(loadGraphItem);
            fileMenu.DropDownItems.Add(saveGraphItem);
            fileMenu.DropDownItems.Add(saveAsGraphItem);

            // Főmenühöz adás
            menuStrip.Items.Add(fileMenu);

            // Menü beállítása a formhoz
            this.MainMenuStrip = menuStrip;
            this.Controls.Add(menuStrip);
            menuStrip.BringToFront();
        }




        private void InitializeDFSReadButton()
        {
            Button readDFSButton = new Button();
            readDFSButton.Text = "DFS beolvasása";
            readDFSButton.Size = new Size(150, 40); // Nagyobb méret
            readDFSButton.Location = new Point(160, this.ClientSize.Height - 50); // Ablak aljára tesszük
            readDFSButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left; // Mozogjon az ablak méretezésekor
            readDFSButton.Click += ReadDFSButton_Click;
            this.Controls.Add(readDFSButton);
        }


        private void InitializeBFSReadButton()
        {
            Button readBFSButton = new Button();
            readBFSButton.Text = "BFS beolvasása";
            readBFSButton.Size = new Size(150, 40); // Nagyobb méret
            readBFSButton.Location = new Point(10, this.ClientSize.Height - 50); // Ablak aljára tesszük
            readBFSButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left; // Mozogjon az ablak méretezésekor
            readBFSButton.Click += ReadBFSButton_Click;
            this.Controls.Add(readBFSButton);
        }

        


            private void InitializeDijkstraReadButton()
        {
            Button readDijkstraButton = new Button();
            readDijkstraButton.Text = "Dijkstra beolvasása";
            readDijkstraButton.Size = new Size(150, 40); // Nagyobb méret
            readDijkstraButton.Location = new Point(310, this.ClientSize.Height - 50); // Ablak aljára tesszük
            readDijkstraButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left; // Mozogjon az ablak méretezésekor
            readDijkstraButton.Click += ReadDijkstraButton_Click;
            this.Controls.Add(readDijkstraButton);
        }

        private void InitializeBellmanFordReadButton()
        {
            Button readBellmanFordButton = new Button();
            readBellmanFordButton.Text = "BellmanFord beolvasása";
            readBellmanFordButton.Size = new Size(150, 40); // Nagyobb méret
            readBellmanFordButton.Location = new Point(460, this.ClientSize.Height - 50); // Ablak aljára tesszük
            readBellmanFordButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left; // Mozogjon az ablak méretezésekor
            readBellmanFordButton.Click += ReadBellmanFordButton_Click;
            this.Controls.Add(readBellmanFordButton);
        }

        


        private void InitializeContextMenu()
        {
            contextMenu = new ContextMenuStrip();

            var addNodeItem = new ToolStripMenuItem("Csúcs hozzáadása");
            addNodeItem.Click += AddNode_Click;

            connectNodesItem = new ToolStripMenuItem("Csúcs összekötése");
            connectNodesItem.Click += ConnectNodes_Click;
            connectNodesItem.Visible = false; // Elrejtjük alapértelmezés szerint

            contextMenu.Items.Add(addNodeItem);
            contextMenu.Items.Add(connectNodesItem); // Hozzáadjuk a menühöz
        }

        private void Form1_Resize(object sender, EventArgs e)
        {
            // Új háttér bitmap létrehozása az új méret alapján
            backgroundBitmap = new Bitmap(panelDrawArea.Width * 3, panelDrawArea.Height * 3);
            bgGraphics = Graphics.FromImage(backgroundBitmap);
            panelDrawArea.Invalidate(); // Frissítjük a rajztáblát
        }


        private void InitializeContextMenuSelect()
        {
            contextMenuSelect = new ContextMenuStrip();

            var delNodeItem = new ToolStripMenuItem("Csúcs törlése");
            delNodeItem.Click += DelNode_Click; // Hozzárendelés

            var selectNodeItem = new ToolStripMenuItem("Csúcs jelölése");
            selectNodeItem.Click += SelectNode_Click; // Hozzárendelé




            contextMenuSelect.Items.Add(selectNodeItem);
            contextMenuSelect.Items.Add(delNodeItem);

        }

        private void InitializeContextMenuEdge()
        {
            contextMenuEdge = new ContextMenuStrip();

            var edgeDirectionItem = new ToolStripMenuItem("Él irányítása");
            var directSmallToLarge = new ToolStripMenuItem("Kisebb számú csúcs → Nagyobb számú csúcs");
            var directLargeToSmall = new ToolStripMenuItem("Nagyobb számú csúcs → Kisebb számú csúcs");
            removeDirection = new ToolStripMenuItem("Irányítás törlése");


            directSmallToLarge.Click += (s, e) => SetEdgeDirection(true);
            directLargeToSmall.Click += (s, e) => SetEdgeDirection(false);
            removeDirection.Click += (s, e) => RemoveEdgeDirection();

            edgeDirectionItem.DropDownItems.Add(directSmallToLarge);
            edgeDirectionItem.DropDownItems.Add(directLargeToSmall);
            edgeDirectionItem.DropDownItems.Add(removeDirection);

            removeDirection.Visible = false;


            contextMenuEdge.Items.Add(edgeDirectionItem); // Hozzáadjuk a menühöz

        }

        //Animáció
        private void StartPathAnimation()
        {
          
            foreach (var node in vertexes)
            {
                node.IsOnPath = false;
            }

         
            currentPathIndex = 0;

           
            if (pathAnimationTimer == null)
            {
                pathAnimationTimer = new Timer();
                pathAnimationTimer.Tick += PathAnimationTimer_Tick;
            }

            pathAnimationTimer.Interval = 500; 
            pathAnimationTimer.Start();
            foreach (var node in vertexes)
            {
                node.IsSelected = false;
                selectednodes.Remove(node);
                Console.WriteLine(selectednodes.Count);

            }
            
            panelDrawArea.Invalidate();



        }

        private void PathAnimationTimer_Tick(object sender, EventArgs e)
        {
            if (bfsPath == null || currentPathIndex >= bfsPath.Count)
            {
              
                pathAnimationTimer.Stop();
                return;
            }

          
            bfsPath[currentPathIndex].IsOnPath = true;

            
            currentPathIndex++;

            
            panelDrawArea.Invalidate();

           
            if (currentPathIndex >= bfsPath.Count)
            {
                
                Timer cleanupTimer = new Timer();
                cleanupTimer.Interval = 2000; // 2 sec
                cleanupTimer.Tick += (s, args) =>
                {
                    cleanupTimer.Stop();
                    cleanupTimer.Dispose();

                   
                    ResetPathHighlighting();
                };
                cleanupTimer.Start();
            }
        }

        private void ResetPathHighlighting()
        {
            if (bfsPath != null)
            {
                foreach (var node in bfsPath)
                {
                    node.IsOnPath = false;
                }
                bfsPath = null;
                currentPathIndex = -1;
                panelDrawArea.Invalidate();
            }
        }


        //mentés betöltés
        private void SaveGraph_Click(object sender, EventArgs e)
        {
            // Ellenőrizzük, hogy van-e legalább egy csúcs a gráfban
            if (vertexes.Count == 0)
            {
                MessageBox.Show("Nem menthető üres gráf! Adjon hozzá legalább egy csúcsot.",
                                "Üres gráf",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);
                AddTextToConsole("Mentés sikertelen: A gráf üres.");
                return;
            }

            if (string.IsNullOrEmpty(lastSavedFilePath))
            {
                SaveGraphAs_Click(sender, e); // még nem volt mentés -> kérjünk fájlnevet
                return;
            }

            SaveGraphToFile(lastSavedFilePath);
        }

        private void SaveGraphAs_Click(object sender, EventArgs e)
        {
            // Ellenőrizzük, hogy van-e legalább egy csúcs a gráfban
            if (vertexes.Count == 0)
            {
                MessageBox.Show("Nem menthető üres gráf! Adjon hozzá legalább egy csúcsot.",
                                "Üres gráf",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);
                AddTextToConsole("Mentés sikertelen: A gráf üres.");
                return;
            }

            SaveFileDialog saveDialog = new SaveFileDialog
            {
                Filter = "JSON fájl (*.json)|*.json",
                Title = "Gráf mentése másként",
                InitialDirectory = autoSaveDir,
                FileName = "graf.json"
            };

            if (saveDialog.ShowDialog() == DialogResult.OK)
            {
                lastSavedFilePath = saveDialog.FileName;
                SaveGraphToFile(lastSavedFilePath);
            }
        }

        private void SaveGraphToFile(string path)
        {
            UpdateNodeIndices();
            UpdateEdgeIndices();

            var graphData = new
            {
                Vertexes = vertexes.Select(n => new
                {
                    n.Index,
                    X = n.Position.X,
                    Y = n.Position.Y
                }).ToList(),

                Edges = edges.Select(edge => new
                {
                    StartIndex = edge.Start.Index,
                    EndIndex = edge.End.Index,
                    edge.Weight,
                    edge.IsDirected,
                    Direction = edge.Direction.ToString()
                }).ToList()
            };

            string json = JsonSerializer.Serialize(graphData, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
            AddTextToConsole($"Gráf mentve ide: {path}");
        }

        private void LoadGraph_Click(object sender, EventArgs e)
        {
            Directory.CreateDirectory(autoSaveDir);

            OpenFileDialog openDialog = new OpenFileDialog
            {
                Filter = "JSON fájl (*.json)|*.json",
                Title = "Gráf betöltése",
                InitialDirectory = autoSaveDir,
                FileName = "last_graph.json"
            };

            if (openDialog.ShowDialog() == DialogResult.OK)
            {
                LoadGraphFromFile(openDialog.FileName);
                lastSavedFilePath = openDialog.FileName; // megjegyezzük, honnan nyitotta
                AddTextToConsole($"Gráf betöltve: {openDialog.FileName}");
            }
        }

        private void LoadGraphFromFile(string path)
        {
            string json = File.ReadAllText(path);
            var graphData = JsonSerializer.Deserialize<JsonElement>(json);

            vertexes.Clear();
            edges.Clear();

            // Csúcsok betöltése
            foreach (var vertexElem in graphData.GetProperty("Vertexes").EnumerateArray())
            {
                int x = vertexElem.GetProperty("X").GetInt32();
                int y = vertexElem.GetProperty("Y").GetInt32();

                vertexes.Add(new Vertex
                {
                    Position = new Point(x, y)
                });
            }

            // Élek betöltése
            foreach (var edgeElem in graphData.GetProperty("Edges").EnumerateArray())
            {
                int startIndex = edgeElem.GetProperty("StartIndex").GetInt32();
                int endIndex = edgeElem.GetProperty("EndIndex").GetInt32();
                double weight = edgeElem.GetProperty("Weight").GetDouble();
                bool isDirected = edgeElem.GetProperty("IsDirected").GetBoolean();
                string directionStr = edgeElem.GetProperty("Direction").GetString();

                Direction direction = Enum.TryParse(directionStr, out Direction d) ? d : Direction.None;

                edges.Add(new Edge
                {
                    Start = vertexes[startIndex],
                    End = vertexes[endIndex],
                    Weight = weight,
                    IsDirected = isDirected,
                    Direction = direction
                });
            }

            BuildAdjacencyMatrix();
            panelDrawArea.Invalidate();
        }



        //élek és csúcsok megrajzolása
        private void PanelDrawArea_Paint(object sender, PaintEventArgs e)
        {
            bgGraphics.Clear(Color.White);

            // élek rajzolása
            foreach (var edge in edges)
            {
                double penThickness = Math.Max(edge.Weight + 2 * 3 / 5, 1.5f);
                using (Pen pen = new Pen(Color.Black, (float)penThickness))
                {
                    DrawEdgeWithDirection(bgGraphics, edge, penThickness, pen);
                }

                // súly mutatás
                if (edge.Weight != 0)
                {
                    Point middlePoint = new Point((edge.Start.Position.X + edge.End.Position.X) / 2,
                                                  (edge.Start.Position.Y + edge.End.Position.Y) / 2);
                    Font font = new Font("Arial", 40);
                    Brush brush = Brushes.Black;
                    bgGraphics.DrawString(edge.Weight.ToString(), font, brush, middlePoint.X * 3, middlePoint.Y * 3 - 55 - (float)penThickness / 2);
                }
            }

            // csúcs rajzolás
            for (int i = 0; i < vertexes.Count; i++)
            {
                var node = vertexes[i];

                
                Brush brush;
                if (node.IsOnPath)
                {
                    brush = Brushes.Red; 
                }
                else
                {
                    brush = Brushes.LightGreen; 
                }

                Font font = new Font("Arial", 30, FontStyle.Bold);
                Brush textBrush = Brushes.Black;
                StringFormat format = new StringFormat()
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };

                int nodeSize = 100;
                int radius = nodeSize / 2;

                Point nodeCenter = new Point(node.Position.X * 3, node.Position.Y * 3);

                
                bgGraphics.FillEllipse(brush, nodeCenter.X - radius, nodeCenter.Y - radius, nodeSize, nodeSize);

                if (node.IsSelected)
                {
                    using (Pen pen = new Pen(Color.DarkGreen, 7))
                    {
                        bgGraphics.DrawEllipse(pen, nodeCenter.X - radius, nodeCenter.Y - radius, nodeSize, nodeSize);
                    }
                }
                else
                {
                    using (Pen pen = new Pen(Color.Black, 3))
                    {
                        bgGraphics.DrawEllipse(pen, nodeCenter.X - radius, nodeCenter.Y - radius, nodeSize, nodeSize);
                    }
                }

                
                bgGraphics.DrawString((i + 1).ToString(), font, textBrush, new PointF(nodeCenter.X, nodeCenter.Y), format);
            }

            e.Graphics.DrawImage(backgroundBitmap, 0, 0, panelDrawArea.Width, panelDrawArea.Height);
        }
        //segédfüggvény irányított élekhez
        private void DrawEdgeWithDirection(Graphics bgGraphics, Edge edge, double penThickness, Pen pen)
        {
            // Az él kezdő- és végpontja
            float startX = edge.Start.Position.X * 3;
            float startY = edge.Start.Position.Y * 3;
            float endX = edge.End.Position.X * 3;
            float endY = edge.End.Position.Y * 3;

            // Rajzoljuk az élet
            bgGraphics.DrawLine(pen, startX, startY, endX, endY);

            // Nyíl rajzolása, ha az él irányított
            if (edge.IsDirected)
            {
                // Nyílfejhez tartozó távolság
                float arrowSize = 70;
                float arrowOffset = 50;

                // Az él irányát meghatározzuk
                float angle;
                PointF arrowStart;

                // Az irányítás logikáját egyszerűsítjük - mindig a Start->End irányban rajzolunk
                angle = (float)Math.Atan2(endY - startY, endX - startX);
                arrowStart = new PointF(
                    (float)(endX - arrowOffset * Math.Cos(angle)),
                    (float)(endY - arrowOffset * Math.Sin(angle))
                );

                // Nyílfejek rajzolása
                PointF arrowEnd1 = new PointF(
                    (float)(arrowStart.X - arrowSize * Math.Cos(angle - Math.PI / 6)),
                    (float)(arrowStart.Y - arrowSize * Math.Sin(angle - Math.PI / 6))
                );

                PointF arrowEnd2 = new PointF(
                    (float)(arrowStart.X - arrowSize * Math.Cos(angle + Math.PI / 6)),
                    (float)(arrowStart.Y - arrowSize * Math.Sin(angle + Math.PI / 6))
                );

                // Rajzoljuk meg a nyílat
                bgGraphics.DrawLine(pen, arrowStart, arrowEnd1);
                bgGraphics.DrawLine(pen, arrowStart, arrowEnd2);

                
            }
        }
        //törlés delete gombbal
        private void Form1_KeyDown(object sender, KeyEventArgs e)
{
    if (e.KeyCode == Keys.Delete || e.KeyCode == Keys.Back)
    {
        if (selectednodes.Count > 0)
        {
            // Másolatot készítünk, mert közben módosítjuk a listát
            var nodesToRemove = new List<Vertex>(selectednodes);

            foreach (var node in nodesToRemove)
            {
                DeleteNode(node);
            }

            selectednodes.Clear();
            panelDrawArea.Invalidate();
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }
}
        //segédfüggvény a gomb törléssel
        private void DeleteNode(Vertex node)
        {
            // Töröljük az összes olyan élt, amely a csúcshoz kapcsolódik
            edges.RemoveAll(edge => edge.Start == node || edge.End == node);

             // Töröljük a csúcsot a listából
            if (vertexes.Contains(node))
            {
            vertexes.Remove(node);
            }

            // Ha ez a csúcs volt a "selectedNode", null-ra állítjuk
            if (selectedNode == node)
            {
            selectedNode = null;
            }

            // Kijelölés törlése
                node.IsSelected = false;
        }

        //egér eventek kezelése
        private void PanelDrawArea_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                foreach (var node in vertexes)
                {
                    double distance = Math.Sqrt(Math.Pow(node.Position.X - e.X, 2) + Math.Pow(node.Position.Y - e.Y, 2));
                    if (distance <= 15) // Ha kattintás egy csúcsra történt
                    {
                        draggingNode = node;
                        break;
                    }
                }
            }
        }


        private void PanelDrawArea_MouseMove(object sender, MouseEventArgs e)
        {
            if (draggingNode != null)
            {
                dragging = true;
                draggingNode.Position = new Point(e.X, e.Y);
                panelDrawArea.Invalidate(); // Újrarajzolás



            }
        }


        private void PanelDrawArea_MouseUp(object sender, MouseEventArgs e)
        {

            draggingNode = null;
            dragging = false;
        }
        private void PanelDrawArea_MouseClick(object sender, MouseEventArgs e)
        {
            connectNodesItem.Visible = false;
            if (e.Button == MouseButtons.Right)
            {
                bool foundEdge = false;
                bool foundNode = false;
                selectedNode = null; // Alapértelmezésben nincs kijelölt csúcs
                selectedEdge = null; // Se él
                foreach (var node in vertexes)
                {
                    double distance = Math.Sqrt(Math.Pow(node.Position.X - e.X, 2) + Math.Pow(node.Position.Y - e.Y, 2));
                    if (distance <= 20) // Ha tényleg egy csúcsra kattintottunk
                    {
                        foundNode = true;
                        selectedNode = node; // Eltároljuk a kijelölt csúcsot
                        contextMenuSelect.Show(panelDrawArea, e.Location); // A csúcs menüjét mutatjuk
                        break; // Kilépünk a ciklusból, mert megtaláltuk
                    }
                }
                foreach (var edge in edges)
                {
                    // Ellenőrzés, hogy az egér bal kattintásakor az élre kattintottak-e
                    float edgeDistance = GetDistanceFromEdge(edge, e.Location);
                    if (edgeDistance <= 10) // Tolerancia az élekhez
                    {
                        selectedEdge = edge;
                        foundEdge = true;
                        contextMenuEdge.Show(panelDrawArea, e.Location);
                        if (edge.IsDirected)
                        {
                            removeDirection.Visible = true;
                        }
                        break;
                    }
                }
                if (!foundNode && !foundEdge) // Ha NEM csúcsra kattintottunk
                {


                    var selectedNodes = vertexes.FindAll(n => n.IsSelected);
                    if (selectedNodes.Count == 2)
                    { // Megnézzük hogy van e már él
                        var existingEdge = edges.FirstOrDefault(existing => (existing.Start == selectedNodes[0] && existing.End == selectedNodes[1]) || (existing.Start == selectedNodes[1] && existing.End == selectedNodes[0]));
                        if (existingEdge != null)
                        {
                            connectNodesItem.Text = "Él törlése";
                        }
                        else
                        {
                            connectNodesItem.Text = "Csúcs összekötése";
                        }
                        connectNodesItem.Visible = true;
                    }
                    contextMenu.Show(panelDrawArea, e.Location); // Az alapértelmezett menüt mutatjuk
                }

                panelDrawArea.Invalidate(); // Újrarajzolás
            }


            else if (e.Button == MouseButtons.Left)
            {


                bool foundEdge = false;
                bool foundNode = false;
                foreach (var node in vertexes)
                {
                    double distance = Math.Sqrt(Math.Pow(node.Position.X - e.X, 2) + Math.Pow(node.Position.Y - e.Y, 2));
                    if (distance <= 20)
                    {
                        foundNode = true;
                        selectedNode = node; // Eltároljuk a kijelölt csúcsot
                        if (!node.IsSelected && !dragging)
                        {


                            node.IsSelected = true;
                            selectednodes.Add(node);
                            Console.WriteLine(selectednodes.Count);
                            break; // Kilépünk a ciklusból, mert megtaláltuk }

                        }
                        else if (node.IsSelected && !dragging)
                        {


                            node.IsSelected = false;
                            selectednodes.Remove(node);
                            Console.WriteLine(selectednodes.Count);
                            break; // Kilépünk a ciklusból, mert megtaláltuk } }
                        }
                    }
                }

                if (!foundNode)
                {
                    foreach (var edge in edges)
                    {
                        // Ellenőrzés, hogy az egér bal kattintásakor az élre kattintottak-e
                        float edgeDistance = GetDistanceFromEdge(edge, e.Location);
                        if (edgeDistance <= 10) // Tolerancia az élekhez
                        {
                            selectedEdge = edge;
                            foundEdge = true;
                            ShowWeightInputBox(edge); // Ha az élre kattintottak, jelenítsük meg a súly módosításához szükséges szövegmezőt

                            break;
                        }
                    }
                }

                if (!foundNode && !foundEdge)
                {
                    // Ha nem kattintottak csúcsra, töröljük az összes kijelölést
                    foreach (var node in vertexes)
                    {
                        node.IsSelected = false;
                        selectednodes.Remove(node);
                        Console.WriteLine(selectednodes.Count);

                    }
                }

                panelDrawArea.Invalidate(); // Újrarajzolás

            }
        }
        //csúcsok kezelése

        //csúcs hozzáadása
        private void AddNode_Click(object sender, EventArgs e)
        {
            if (panelDrawArea.PointToClient(Cursor.Position) is Point location)
            {
                vertexes.Add(new Vertex { Position = location }); // Új csúcsot adunk hozzá
                panelDrawArea.Invalidate(); // Újrarajzolás
            }
        }
        //csúcs törlése
        private void DelNode_Click(object sender, EventArgs e)
        {
            if (selectedNode != null)
            {
                // Az élek törlése, amelyek a kiválasztott csúcsot tartalmazzák
                edges.RemoveAll(edge => edge.Start == selectedNode || edge.End == selectedNode);

                // A csúcs törlése
                selectedNode.IsSelected = false;
                vertexes.Remove(selectedNode); // Töröljük a kiválasztott csúcsot
                selectednodes.Remove(selectedNode);
                selectedNode = null;
                Console.WriteLine(selectednodes.Count);
                
                

                panelDrawArea.Invalidate(); // Frissítjük a rajzpanelt
            }
        }
        //csúcs kijelölés

        private void SelectNode_Click(object sender, EventArgs e)
        {
            if (selectedNode != null)
            {
                if (selectedNode.IsSelected) { selectedNode.IsSelected = false; selectednodes.Remove(selectedNode); } else { selectedNode.IsSelected = true; selectednodes.Add(selectedNode); }
                Console.WriteLine(selectednodes.Count);
                selectedNode = null;
                panelDrawArea.Invalidate(); // Frissítjük a rajzpanelt
            }
        }

        //él létrehozása
        private void ConnectNodes_Click(object sender, EventArgs e)
        {
            var selectedNodes = vertexes.FindAll(n => n.IsSelected);
            if (selectedNodes.Count == 2)
            {
                // Ellenőrizzük, hogy már létezik-e él a két csúcs között
                var existingEdge = edges.FirstOrDefault(edge => (edge.Start == selectedNodes[0] && edge.End == selectedNodes[1]) ||
                                                                (edge.Start == selectedNodes[1] && edge.End == selectedNodes[0]));
                if (existingEdge != null)
                {
                    // Ha van él, töröljük
                    edges.Remove(existingEdge);
                    selectedEdge = null; // Az él törlésével töröljük a kijelölést
                }
                else
                {
                    // Ha nincs él, létrehozzuk
                    edges.Add(new Edge { Start = selectedNodes[0], End = selectedNodes[1] });
                    foreach (var node in vertexes) { node.IsSelected = false; selectednodes.Remove(node); Console.WriteLine(selectednodes.Count); }
                }
                panelDrawArea.Invalidate(); // Újrarajzolás
            }
        }
        //él irányítása
        //él iránya
        private void SetEdgeDirection(bool smallToLarge)
        {
            if (selectedEdge != null)
            {
                // First, ensure all node indices are up to date
                UpdateNodeIndices();

                Edge edge = selectedEdge;
                Vertex start = edge.Start;
                Vertex end = edge.End;

                // Determine if we need to swap the vertexes based on their indices
                bool shouldSwap = false;
                if (smallToLarge)
                {
                    // If we want direction from smaller to larger index, but start has larger index
                    shouldSwap = start.Index > end.Index;
                }
                else
                {
                    // If we want direction from larger to smaller index, but start has smaller index
                    shouldSwap = start.Index < end.Index;
                }

                // Swap vertexes if needed
                if (shouldSwap)
                {
                    edge.Start = end;
                    edge.End = start;
                }

                edge.IsDirected = true;
                edge.Direction = smallToLarge ? Direction.Forward : Direction.Backward;

                // Debug information
                Console.WriteLine($"Él iránya beállítva: {edge.Start.Index + 1} -> {edge.End.Index + 1}, IsDirected: {edge.IsDirected}, Direction: {edge.Direction}");

                // Rebuild the adjacency matrix
                BuildAdjacencyMatrix();

                // Redraw everything
                backgroundBitmap = new Bitmap(panelDrawArea.Width * 3, panelDrawArea.Height * 3);
                bgGraphics = Graphics.FromImage(backgroundBitmap);
                panelDrawArea.Invalidate();
            }
        }
        //él irányítás törlése
        private void RemoveEdgeDirection()
        {
            if (selectedEdge != null)
            {
                Edge edge = selectedEdge;
                edge.IsDirected = false;
                edge.Direction = Direction.None; // Irány eltávolítása
                removeDirection.Visible = false;

                // Tisztítsuk meg a path-ot
                ResetPathHighlighting();

                // Frissítsük az adjacency mátrixot is
                BuildAdjacencyMatrix();

                // Debug információ
                Console.WriteLine($"Él iránya törölve: {edge.Start.Index + 1} - {edge.End.Index + 1}, IsDirected: {edge.IsDirected}");

                // Teljes rajzolási terület frissítése
                backgroundBitmap = new Bitmap(panelDrawArea.Width * 3, panelDrawArea.Height * 3);
                bgGraphics = Graphics.FromImage(backgroundBitmap);
                panelDrawArea.Invalidate();
            }
        }
        //él súlyozása

        private void ShowWeightInputBox(Edge edge)
        {


            // Ha már van aktív szövegmező, töröljük
            if (panelDrawArea.Controls.OfType<TextBox>().Any())
            {
                var existingTextBox = panelDrawArea.Controls.OfType<TextBox>().First();
                panelDrawArea.Controls.Remove(existingTextBox);
            }

            // Hozzuk létre az új szövegmezőt a súly módosításához
            TextBox weightTextBox = new TextBox();
            weightTextBox.Text = edge.Weight.ToString();
            weightTextBox.Location = new Point((edge.Start.Position.X + edge.End.Position.X) / 2, (edge.Start.Position.Y + edge.End.Position.Y) / 2);
            weightTextBox.Size = new Size(60, 20);



            // A számok beírását korlátozó esemény
            weightTextBox.KeyPress += (s, e) =>
            {
                // Engedélyezzük a számjegyeket, a decimális pontot, a backspace-t
                if (!char.IsDigit(e.KeyChar) && e.KeyChar != ',' && e.KeyChar != (char)8)
                {
                    // Ha mínuszjelet próbál bevinni
                    if (e.KeyChar == '-')
                    {
                        // Csak akkor engedélyezzük, ha a mínuszjel az elején kerül beírásra
                        // és még nincs benne a szövegben
                        if (weightTextBox.SelectionStart != 0 || weightTextBox.Text.Contains("-"))
                        {
                            e.Handled = true;
                        }
                    }
                    else
                    {
                        e.Handled = true; // Egyéb karaktereket ne engedélyezzen
                    }
                }
            };


            // Ha az InputBox fókusza elvész (pl. ha máshová kattintunk)
            weightTextBox.LostFocus += (s, e) =>
            {
                SaveWeightAndHide(weightTextBox, edge);
            };

            MouseClick += (s, e) =>
            {
                // Ha a kattintás nem a weightTextBox területére esik
                if (!weightTextBox.Bounds.Contains(e.Location))
                {
                    SaveWeightAndHide(weightTextBox, edge);
                }
            };

            weightTextBox.MouseLeave += (s, e) =>
            {
                SaveWeightAndHide(weightTextBox, edge);
            };
            // Ha Enter gombot nyomnak
            weightTextBox.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    SaveWeightAndHide(weightTextBox, edge);
                }
            };

            // MouseClick események a Form szintjén
            this.MouseClick += (s, e) =>
            {
                // Ha nem a TextBox-ra kattintunk, elrejtjük a szövegmezőt
                if (!weightTextBox.Focused && !weightTextBox.Bounds.Contains(e.Location))
                {
                    SaveWeightAndHide(weightTextBox, edge);
                }
            };

            panelDrawArea.Controls.Add(weightTextBox); // Hozzáadjuk a panelhez
            weightTextBox.Focus(); // Ráállítjuk a fókuszt
        }

        private void SaveWeightAndHide(TextBox weightTextBox, Edge edge)
        {
            if (double.TryParse(weightTextBox.Text, out double newWeight))
            {
                edge.Weight = newWeight;
            }
            panelDrawArea.Controls.Remove(weightTextBox); // Elrejtjük a szövegmezőt
            panelDrawArea.Invalidate(); // Újrarajzolás
        }

        private float GetDistanceFromEdge(Edge edge, Point point)
        {
            // Az él kezdő- és végpontjának koordinátái
            float x1 = edge.Start.Position.X;
            float y1 = edge.Start.Position.Y;
            float x2 = edge.End.Position.X;
            float y2 = edge.End.Position.Y;

            // A pont vektorának kiszámítása az él kezdőpontjához képest
            float A = point.X - x1;
            float B = point.Y - y1;

            // Az él irányvektora
            float C = x2 - x1;
            float D = y2 - y1;

            // Skaláris szorzat kiszámítása (A és B vetítése az él irányvektorára)
            float dot = A * C + B * D;

            // Az él hosszának négyzete (hogy ne kelljen gyököt vonni, így gyorsabb)
            float len_sq = C * C + D * D;

            // Paraméter kiszámítása, amely megadja, hogy a vetített pont hol helyezkedik el az élen
            float param = -1;
            if (len_sq != 0) // Nullával osztás elkerülése (ha az él hossza nem nulla)
                param = dot / len_sq;

            float xx, yy; // A legközelebbi pont koordinátái az élen

            if (param < 0)
            {
                // Ha param < 0, akkor a vetített pont az él kezdőpontja előtt van, így a legközelebbi pont az él kezdőpontja
                xx = x1;
                yy = y1;
            }
            else if (param > 1)
            {
                // Ha param > 1, akkor a vetített pont az él végpontja után van, így a legközelebbi pont az él végpontja
                xx = x2;
                yy = y2;
            }
            else
            {
                // Ha 0 ≤ param ≤ 1, akkor a vetített pont az élen van
                xx = x1 + param * C;
                yy = y1 + param * D;
            }

            // A legközelebbi pont és a kattintott pont közötti távolság kiszámítása
            float dx = point.X - xx;
            float dy = point.Y - yy;
            return (float)Math.Sqrt(dx * dx + dy * dy); // Euklideszi távolság
        }



        /*DFS
        *BFS
        *Dijkstra
        *Bellman-Ford Algoritmus
        */

        private void AddTextToConsole(string text)
        {
            // Ha szeretnéd, hogy a szöveg mindig új sorban jelenjen meg
            consoleBox.AppendText(text + Environment.NewLine);

            // Görgetés a legújabb sorra
            consoleBox.SelectionStart = consoleBox.Text.Length;
            consoleBox.ScrollToCaret();
        }

        //algoritmusok és szomszédági mátrix beolvasása
        private void ReadDFSButton_Click(object sender, EventArgs e)
        {
            UpdateNodeIndices();
            BuildAdjacencyMatrix();
            
            try
            {
                bfsPath = null;
                currentPathIndex = -1;

                
                if (selectednodes.Count != 2)
                {
                    AddTextToConsole("Hiba: Pontosan két csúcsot kell kijelölni a DFS futtatásához!");
                    

                    MessageBox.Show("Pontosan két csúcsot kell kijelölni a DFS futtatásához!",
                                "Nem megfelelő csúcs szám",
                               MessageBoxButtons.OK,
                               MessageBoxIcon.Warning);
                    return;
                }

                Vertex startNode = selectednodes[0];
                Vertex endNode = selectednodes[1];

                AddTextToConsole($"DFS indítása: Kezdőcsúcs = {startNode.Index + 1}, Célcsúcs = {endNode.Index + 1}");

                HashSet<Vertex> visited = new HashSet<Vertex>();
                List<Vertex> path = new List<Vertex>();

                bool found = DFS(startNode, endNode, visited, path);

                if (found)
                {
                    AddTextToConsole("\nDFS által talált út:");
                    foreach (var node in path)
                    {
                        AddTextToConsole($"  Csúcs {node.Index + 1}");
                    }

                    bfsPath = path;
                    StartPathAnimation();
                }
                else
                {
                    AddTextToConsole($"Nincs út a {startNode.Index + 1}. és {endNode.Index + 1}. csúcs között!");
                }
            }
            catch (Exception ex)
            {
                AddTextToConsole($"Hiba a DFS során: {ex.Message}");
            }
        }

        private bool DFS(Vertex current, Vertex target, HashSet<Vertex> visited, List<Vertex> path)
        {
            visited.Add(current);
            path.Add(current);
            AddTextToConsole($"\nBelépés DFS-be: Csúcs {current.Index + 1}");

            if (current == target)
            {
                AddTextToConsole($"Célcsúcs {target.Index + 1} megtalálva!");
                return true;
            }

            List<Vertex> neighbors = GetNeighbors(current);
            AddTextToConsole($"  Szomszédok: {string.Join(", ", neighbors.Select(n => n.Index + 1))}");

            foreach (var neighbor in neighbors)
            {
                if (!visited.Contains(neighbor))
                {
                    AddTextToConsole($"    DFS hívás: {current.Index + 1} → {neighbor.Index + 1}");
                    if (DFS(neighbor, target, visited, path))
                        return true;
                    else
                        AddTextToConsole($"    Visszalépés: {neighbor.Index + 1} zsákutca!");
                }
                else
                {
                    AddTextToConsole($"    {neighbor.Index + 1} már látogatott, kihagyjuk.");
                }
            }

            AddTextToConsole($"Zsákutca! Csúcs {current.Index + 1} eltávolítva az útvonalból.");
            visited.Remove(current);
            path.Remove(current);

            return false;
        }




        private void ReadBFSButton_Click(object sender, EventArgs e)
        {
            UpdateNodeIndices();
            BuildAdjacencyMatrix();
            try
            {
                bfsPath = null;
                currentPathIndex = -1;

                if (selectednodes.Count != 2)
                {
                    AddTextToConsole("Hiba: Pontosan két csúcsot kell kijelölni a BFS futtatásához!");
                    MessageBox.Show("Pontosan két csúcsot kell kijelölni a BFS futtatásához!",
                              "Nem megfelelő csúcs szám",
                             MessageBoxButtons.OK,
                             MessageBoxIcon.Warning);
                    return;
                }

                Vertex startNode = selectednodes[0];
                Vertex endNode = selectednodes[1];

                AddTextToConsole($"BFS indítása: Kezdőcsúcs = {startNode.Index + 1}, Célcsúcs = {endNode.Index + 1}");

                
                List<Vertex> path = BFS(startNode, endNode);

                if (path != null && path.Count > 0)
                {
                    AddTextToConsole("\nBFS által talált út:");
                    foreach (var node in path)
                    {
                        AddTextToConsole($"  Csúcs {node.Index + 1}");
                    }

                    bfsPath = path;
                    StartPathAnimation();
                }
                else
                {
                    AddTextToConsole($"Nincs út a {startNode.Index + 1}. és {endNode.Index + 1}. csúcs között!");
                }
            }
            catch (Exception ex)
            {
                AddTextToConsole($"Hiba a BFS során: {ex.Message}");
            }
        }

        private List<Vertex> BFS(Vertex startNode, Vertex endNode)
        {
            UpdateNodeIndices();
           
            try
            {
                Queue<Vertex> queue = new Queue<Vertex>();
                Dictionary<Vertex, bool> visited = vertexes.ToDictionary(n => n, n => false);
                Dictionary<Vertex, Vertex> parent = vertexes.ToDictionary(n => n, n => (Vertex)null);

                visited[startNode] = true;
                queue.Enqueue(startNode);
                AddTextToConsole($"Kezdőcsúcs {startNode.Index + 1} berakva a sorba");

                while (queue.Count > 0)
                {
                    Vertex currentNode = queue.Dequeue();
                    AddTextToConsole($"\nFeldolgozás: Csúcs {currentNode.Index + 1}");

                    if (currentNode == endNode)
                    {
                        AddTextToConsole($"Célcsúcs {endNode.Index + 1} megtalálva!");
                        break;
                    }

                    List<Vertex> neighbors = GetNeighbors(currentNode);
                    AddTextToConsole($"  Szomszédok: {string.Join(", ", neighbors.Select(n => n.Index + 1))}");

                    foreach (var neighbor in neighbors)
                    {
                        if (!visited[neighbor])
                        {
                            visited[neighbor] = true;
                            parent[neighbor] = currentNode;
                            queue.Enqueue(neighbor);
                            AddTextToConsole($"    Csúcs {neighbor.Index + 1} berakva a sorba");
                        }
                        else
                        {
                            AddTextToConsole($"    Csúcs {neighbor.Index + 1} már látogatott, kihagyjuk");
                        }
                    }
                }

                if (!visited[endNode])
                {
                    AddTextToConsole("Nincs út a célcsúcshoz!");
                    return null;
                }

                List<Vertex> path = new List<Vertex>();
                for (Vertex current = endNode; current != null; current = parent[current])
                    path.Add(current);

                path.Reverse();
                return path;
            }
            catch (Exception ex)
            {
                AddTextToConsole($"Hiba a BFS során: {ex.Message}");
                return null;
            }
        }


        private void ReadDijkstraButton_Click(object sender, EventArgs e)
        {
            try
            {
                bfsPath = null;
                currentPathIndex = -1;

                if (selectednodes.Count != 1)
                {
                    AddTextToConsole("Hiba: Pontosan egy csúcsot kell kijelölni a Dijkstra futtatásához!");
                    MessageBox.Show("Pontosan egy csúcsot kell kijelölni a Dijkstra futtatásához!",
                              "Nem megfelelő csúcs szám",
                             MessageBoxButtons.OK,
                             MessageBoxIcon.Warning);
                    return;
                }

                Vertex startNode = selectednodes[0];
                AddTextToConsole($"Dijkstra algoritmus indítása. Kezdőcsúcs: {startNode.Index + 1}");

                UpdateNodeIndices();
                UpdateEdgeIndices();
                BuildAdjacencyMatrix();

                bool vanNegativEl = edges.Any(edge => edge.Weight <= 0);
                if (vanNegativEl)
                {
                    AddTextToConsole("Hiba: A gráf negatív súlyú éleket tartalmaz,vagy nincs súlya az éleknek, Dijkstra algoritmus nem futtatható!");
                    MessageBox.Show(" A gráf negatív súlyú éleket tartalmaz,vagy nincs súlya az éleknek, Dijkstra algoritmus nem futtatható!",
                              "Nem megfelelő súlyú él",
                             MessageBoxButtons.OK,
                             MessageBoxIcon.Warning);

                    return;
                }

                // Inicializálás
                Dictionary<Vertex, double> distance = vertexes.ToDictionary(n => n, n => double.PositiveInfinity);
                Dictionary<Vertex, Vertex> previous = vertexes.ToDictionary(n => n, n => (Vertex)null);
                HashSet<Vertex> unvisited = new HashSet<Vertex>(vertexes);
                distance[startNode] = 0;

                AddTextToConsole("Kezdeti távolságok beállítva:");
                AddTextToConsole($"  Minden csúcs távolsága végtelen, kivéve a kezdőcsúcsot ({startNode.Index + 1} → 0)");

                while (unvisited.Count > 0)
                {
                    // Legkisebb távolságú csúcs keresése
                    Vertex current = unvisited.OrderBy(n => distance[n]).FirstOrDefault();
                    if (current == null || double.IsPositiveInfinity(distance[current]))
                    {
                        AddTextToConsole("Nincs további elérhető csúcs!");
                        break;
                    }

                    AddTextToConsole($"\nAktuális csúcs: {current.Index + 1}, Távolság: {distance[current]}");
                    unvisited.Remove(current);

                    // Szomszédok feldolgozása
                    List<Vertex> neighbors = GetNeighbors(current);
                    AddTextToConsole($"  Szomszédok: {string.Join(", ", neighbors.Select(n => n.Index + 1))}");

                    foreach (var neighbor in neighbors)
                    {
                        if (!unvisited.Contains(neighbor)) continue;

                        Edge connectionEdge = edges.FirstOrDefault(edge =>
                            (edge.Start == current && edge.End == neighbor) ||
                            (edge.End == current && edge.Start == neighbor));

                        if (connectionEdge == null) continue;

                        double alt = distance[current] + connectionEdge.Weight;
                        AddTextToConsole($"    Él súlya {current.Index + 1} → {neighbor.Index + 1}: {connectionEdge.Weight}");
                        AddTextToConsole($"    Új távolság: {distance[current]} + {connectionEdge.Weight} = {alt}");

                        if (alt < distance[neighbor])
                        {
                            distance[neighbor] = alt;
                            previous[neighbor] = current;
                            AddTextToConsole($"    Frissítve: {neighbor.Index + 1} távolsága = {alt}, előző = {current.Index + 1}");
                        }
                        else
                        {
                            AddTextToConsole($"    Nem változott: {neighbor.Index + 1} távolsága = {distance[neighbor]}");
                        }
                    }
                }

                // Útvonalak kiírása
                AddTextToConsole("\nDijkstra algoritmus eredménye:");
                foreach (var node in vertexes)
                {
                    if (previous[node] == null || double.IsPositiveInfinity(distance[node]))
                    {
                        AddTextToConsole($"  Nincs út {startNode.Index + 1} → {node.Index + 1}");
                    }
                    else
                    {
                        List<Vertex> path = new List<Vertex>();
                        for (Vertex curr = node; curr != null; curr = previous[curr])
                            path.Add(curr);
                        path.Reverse();

                        AddTextToConsole($"  Legrövidebb út {startNode.Index + 1} → {node.Index + 1}:");

                        double totalDistance = 0;
                        for (int i = 0; i < path.Count - 1; i++)
                        {
                            Edge connectionEdge = edges.FirstOrDefault(edge =>
                                (edge.Start == path[i] && edge.End == path[i + 1]) ||
                                (edge.End == path[i] && edge.Start == path[i + 1]));

                            if (connectionEdge != null)
                            {
                                totalDistance += connectionEdge.Weight;
                                AddTextToConsole($"    {path[i].Index + 1} → {path[i + 1].Index + 1} (súly: {connectionEdge.Weight})");
                            }
                        }
                        AddTextToConsole($"    Teljes távolság: {totalDistance}");
                    }
                }

                // Összegzés
                AddTextToConsole("\nÖsszegzés: csúcsok távolságai a kezdőcsúcsból:");
                foreach (var node in vertexes)
                {
                    string msg = double.IsPositiveInfinity(distance[node])
                        ? $"{node.Index + 1}. csúcs nem elérhető"
                        : $"{node.Index + 1}. csúcs távolsága: {distance[node]}";
                    AddTextToConsole("  " + msg);
                }
            }
            catch (Exception ex)
            {
                AddTextToConsole($"Hiba a Dijkstra algoritmus során: {ex.Message}");
            }
        }

        private void ReadBellmanFordButton_Click(object sender, EventArgs e)
        {
            try
            {
                UpdateNodeIndices();
                UpdateEdgeIndices();
                bfsPath = null;
                currentPathIndex = -1;

                if (selectednodes.Count != 1)
                {
                    AddTextToConsole("Hiba: Pontosan egy csúcsot kell kijelölni a Bellman-Ford futtatásához!");
                    MessageBox.Show(" Pontosan egy csúcsot kell kijelölni a Bellman-Ford futtatásához!",
                             "Nem megfelelő csúcsszám",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                    return;
                }

                foreach (var edge in edges)
                {
                    if (!edge.IsDirected && edge.Weight < 0)
                    {
                        AddTextToConsole($"Figyelem: Irányítatlan negatív él {edge.Start.Index + 1} ↔ {edge.End.Index + 1} (súly: {edge.Weight}) – automatikusan negatív kört hozhat létre.");
                        MessageBox.Show($"Irányítatlan negatív él {edge.Start.Index + 1} ↔ {edge.End.Index + 1} (súly: {edge.Weight}) – automatikusan negatív kört hozhat létre.",
                             "Irányítatlan negatív él",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                    }
                }

                Vertex start = selectednodes[0];
                AddTextToConsole($"Bellman-Ford algoritmus indítása. Kezdőcsúcs: {start.Index + 1}");

                var dist = vertexes.ToDictionary(n => n, n => double.PositiveInfinity);
                var prev = vertexes.ToDictionary(n => n, n => (Vertex)null);
                dist[start] = 0;

                AddTextToConsole("Kezdeti távolságok beállítva: kezdőcsúcs távolsága = 0, minden más csúcs végtelen.");

                // |V| - 1 relaxációs kör
                for (int i = 0; i < vertexes.Count - 1; i++)
                {
                    AddTextToConsole($"\n{i + 1}. iteráció:");
                    bool updated = false;
                    var handled = new HashSet<(int, int)>();

                    foreach (var edge in edges)
                    {
                        Vertex u = edge.Start, v = edge.End;
                        double w = edge.Weight;

                        if (edge.IsDirected)
                        {
                            updated |= Relax(u, v, w, dist, prev);
                        }
                        else
                        {
                            var key = u.Index < v.Index ? (u.Index, v.Index) : (v.Index, u.Index);
                            if (handled.Contains(key)) continue;
                            handled.Add(key);

                            updated |= Relax(u, v, w, dist, prev);
                            updated |= Relax(v, u, w, dist, prev);
                        }
                    }

                    if (!updated)
                    {
                        AddTextToConsole("  Nincs további frissítés, kilépés az iterációból korábban.");
                        break;
                    }
                }

                UpdateNodeIndices();
                UpdateEdgeIndices();

                // Negatív kör ellenőrzése
                AddTextToConsole("\nNegatív kör ellenőrzése...");
                var directedEdges = new List<(Vertex u, Vertex v, double weight)>();
                foreach (var edge in edges)
                {
                    directedEdges.Add((edge.Start, edge.End, edge.Weight));
                    if (!edge.IsDirected)
                        directedEdges.Add((edge.End, edge.Start, edge.Weight));
                }

                bool foundCycle = false;
                foreach (var (u, v, w) in directedEdges)
                {
                    if (dist[u] != double.PositiveInfinity && dist[u] + w < dist[v])
                    {
                        foundCycle = true;
                        
                        break;
                    }
                }

                if (foundCycle)
                {
                    AddTextToConsole("Negatív súlyú kör észlelve a gráfban!");
                    return;
                }

                // Eredmények kiírása
                AddTextToConsole("\nLegrövidebb utak a kezdőcsúcsból:");
                foreach (var node in vertexes)
                {
                    if (dist[node] == double.PositiveInfinity)
                    {
                        AddTextToConsole($"  Csúcs {node.Index + 1}: nem elérhető.");
                        continue;
                    }

                    AddTextToConsole($"  Csúcs {node.Index + 1}: távolság = {dist[node]}");

                    var path = new Stack<Vertex>();
                    for (Vertex curr = node; curr != null; curr = prev[curr])
                        path.Push(curr);

                    string pathStr = string.Join(" → ", path.Select(n => n.Index + 1));
                    AddTextToConsole($"    Útvonal: {pathStr}");
                }
            }
            catch (Exception ex)
            {
                AddTextToConsole($"Hiba a Bellman-Ford algoritmus során: {ex.Message}");
            }
        }


        private bool Relax(Vertex u, Vertex v, double weight, Dictionary<Vertex, double> dist, Dictionary<Vertex, Vertex> prev)
{
    if (dist[u] != double.PositiveInfinity && dist[u] + weight < dist[v])
    {
        dist[v] = dist[u] + weight;
        prev[v] = u;
        return true;
    }
    return false;
}


        // Helper method to get all valid neighbors of a node
        private List<Vertex> GetNeighbors(Vertex node)
        {
            List<Vertex> neighbors = new List<Vertex>();

            foreach (var otherNode in vertexes)
            {
                if (node == otherNode) continue; // Skip self

                bool isNeighbor = false;

                // Check if there is an edge from node to otherNode
                if (adjacencyMatrix.ContainsKey((node, otherNode)))
                {
                    var (weight, direction) = adjacencyMatrix[(node, otherNode)];

                    // Check direction constraints
                    if (direction == Direction.None ||
                        (direction == Direction.Forward && node.Index < otherNode.Index) ||
                        (direction == Direction.Backward && node.Index > otherNode.Index))
                    {
                        isNeighbor = true;
                    }
                }

                if (isNeighbor)
                {
                    neighbors.Add(otherNode);
                }
            }

            return neighbors;
        }
        private void BuildAdjacencyMatrix()
        {
            adjacencyMatrix.Clear(); // Töröljük a mátrixot új beolvasás előtt

            foreach (var edge in edges)
            {
                int startIdx = edge.Start.Index;
                int endIdx = edge.End.Index;
                adjacencyMatrix[(edge.Start, edge.End)] = (edge.Weight, edge.Direction);
                if (!edge.IsDirected)
                {
                    adjacencyMatrix[(edge.End, edge.Start)] = (edge.Weight, edge.Direction);
                }
            }
        }
        // Update node indices whenever needed
        private void UpdateNodeIndices()
        {
            for (int i = 0; i < vertexes.Count; i++)
            {
                vertexes[i].Index = i;
            }
        }
        private void UpdateEdgeIndices()
        {
            for (int i = 0; i < edges.Count; i++)
            {
                edges[i].Index = i;
            }
        }
        private void panelDrawArea_Paint_1(object sender, PaintEventArgs e)
        {

        }
    }
}