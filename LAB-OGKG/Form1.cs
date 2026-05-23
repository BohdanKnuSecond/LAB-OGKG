using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LAB_OGKG
{
    public partial class Form1 : Form
    {
        private List<PointF> points = new List<PointF>();
        private List<PointF> hull = new List<PointF>();
        private RectangleF bestRect = RectangleF.Empty;
        private const int PointCount = 50;

        public Form1()
        {
            InitializeComponent();
            pbCanvas.Paint += PbCanvas_Paint;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            GeneratePoints();
            hull = BuildConvexHull(points);
            bestRect = FindLargestInscribedRect(hull);
            pbCanvas.Invalidate();
        }


        // Генерація випадкових точок
        
        private void GeneratePoints()
        {
            Random rand = new Random();
            points.Clear();
            int margin = 30;
            int w = pbCanvas.Width;
            int h = pbCanvas.Height;

            for (int i = 0; i < PointCount; i++)
            {
                float x = rand.Next(margin, w - margin);
                float y = rand.Next(margin, h - margin);
                points.Add(new PointF(x, y));
            }
        }

       
        // Векторний добуток
    
        private float Cross(PointF O, PointF A, PointF B)
        {
            return (A.X - O.X) * (B.Y - O.Y) - (A.Y - O.Y) * (B.X - O.X);
        }

      
        // Алгоритм Ендрю — опукла оболонка O(N log N)
        
        private List<PointF> BuildConvexHull(List<PointF> pts)
        {
            if (pts.Count < 3) return pts.ToList();

            var sorted = pts.OrderBy(p => p.X).ThenBy(p => p.Y).ToList();
            int n = sorted.Count;
            int k = 0;
            var H = new PointF[2 * n];

            // Нижня частина
            for (int i = 0; i < n; i++)
            {
                while (k >= 2 && Cross(H[k - 2], H[k - 1], sorted[i]) <= 0)
                    k--;
                H[k++] = sorted[i];
            }

            // Верхня частина
            int lower = k + 1;
            for (int i = n - 2; i >= 0; i--)
            {
                while (k >= lower && Cross(H[k - 2], H[k - 1], sorted[i]) <= 0)
                    k--;
                H[k++] = sorted[i];
            }

            return H.Take(k - 1).ToList();
        }

        
        // Для заданого y знаходимо ліву та праву межу оболонки
        
        private bool GetXRange(List<PointF> h, float y, out float xMin, out float xMax)
        {
            var xs = new List<float>();
            int n = h.Count;

            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                PointF p1 = h[i], p2 = h[j];
                float yLo = Math.Min(p1.Y, p2.Y);
                float yHi = Math.Max(p1.Y, p2.Y);

                if (y < yLo - 0.001f || y > yHi + 0.001f)
                    continue;

                if (Math.Abs(p2.Y - p1.Y) < 0.001f)
                {
                    xs.Add(p1.X);
                    xs.Add(p2.X);
                }
                else
                {
                    float t = (y - p1.Y) / (p2.Y - p1.Y);
                    t = Math.Max(0f, Math.Min(1f, t));
                    xs.Add(p1.X + t * (p2.X - p1.X));
                }
            }

            if (xs.Count == 0)
            {
                xMin = xMax = 0;
                return false;
            }

            xMin = xs.Min();
            xMax = xs.Max();
            return xMax - xMin > 0.01f;
        }

       
        // Найбільший вписаний осьовий прямокутник
        //
        // Збираємо y-координати вершин оболонки + проміжні рівні.
        // Для кожної пари (yTop, yBot) знаходимо найвужчий x-діапазон
        // серед усіх критичних y-рівнів між ними.
      
        private RectangleF FindLargestInscribedRect(List<PointF> h)
        {
            if (h.Count < 3) return RectangleF.Empty;

            // Усі унікальні y-координати вершин
            var ysVertex = h.Select(p => p.Y).Distinct().OrderBy(y => y).ToList();

            // Будуємо розширений набір y-кандидатів:
            // вершини + 3 проміжні рівні між кожною парою сусідніх вершин
            var candidates = new SortedSet<float>();
            foreach (var y in ysVertex)
                candidates.Add(y);

            for (int i = 0; i < ysVertex.Count - 1; i++)
            {
                float y1 = ysVertex[i], y2 = ysVertex[i + 1];
                for (int k = 1; k <= 3; k++)
                    candidates.Add(y1 + (y2 - y1) * k / 4f);
            }

            var candList = candidates.ToList();

            float bestArea = 0;
            RectangleF best = RectangleF.Empty;

            for (int i = 0; i < candList.Count; i++)
            {
                for (int j = i + 1; j < candList.Count; j++)
                {
                    float yTop = candList[i];
                    float yBot = candList[j];
                    float height = yBot - yTop;
                    if (height < 0.1f) continue;

                    float xLeft, xRight;
                    float xMinT, xMaxT, xMinB, xMaxB;

                    // Перевіряємо yTop і yBot
                    if (!GetXRange(h, yTop, out xMinT, out xMaxT)) continue;
                    if (!GetXRange(h, yBot, out xMinB, out xMaxB)) continue;

                    xLeft = Math.Max(xMinT, xMinB);
                    xRight = Math.Min(xMaxT, xMaxB);

                    if (xRight - xLeft < 0.01f) continue;

                    // Перевіряємо ВСІ вершинні y-рівні між yTop та yBot
                    bool valid = true;
                    foreach (var y in ysVertex)
                    {
                        if (y > yTop + 0.001f && y < yBot - 0.001f)
                        {
                            float xMinM, xMaxM;
                            if (GetXRange(h, y, out xMinM, out xMaxM))
                            {
                                xLeft = Math.Max(xLeft, xMinM);
                                xRight = Math.Min(xRight, xMaxM);
                            }
                        }
                    }

                    // Перевіряємо середини між сусідніми вершинами
                    for (int k = 0; k < ysVertex.Count - 1; k++)
                    {
                        float yMid = (ysVertex[k] + ysVertex[k + 1]) / 2f;
                        if (yMid > yTop + 0.001f && yMid < yBot - 0.001f)
                        {
                            float xMinM, xMaxM;
                            if (GetXRange(h, yMid, out xMinM, out xMaxM))
                            {
                                xLeft = Math.Max(xLeft, xMinM);
                                xRight = Math.Min(xRight, xMaxM);
                            }
                        }
                    }

                    if (xRight - xLeft < 0.01f) continue;

                    float width = xRight - xLeft;
                    float area = width * height;

                    if (area > bestArea)
                    {
                        bestArea = area;
                        best = new RectangleF(xLeft, yTop, width, height);
                    }
                }
            }

            return best;
        }


        // Відмалювання
     
        private void PbCanvas_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.White);

            // 1. Опукла оболонка
            if (hull.Count > 2)
            {
                using (var brush = new SolidBrush(Color.FromArgb(40, Color.Gray)))
                    g.FillPolygon(brush, hull.ToArray());

                using (var pen = new Pen(Color.DarkBlue, 2))
                    g.DrawPolygon(pen, hull.ToArray());
            }

            // 2. Вписаний прямокутник
            if (bestRect != RectangleF.Empty)
            {
                using (var brush = new SolidBrush(Color.FromArgb(150, Color.Green)))
                    g.FillRectangle(brush, bestRect);

                using (var pen = new Pen(Color.DarkGreen, 2))
                    g.DrawRectangle(pen, bestRect.X, bestRect.Y, bestRect.Width, bestRect.Height);

                string areaText = $"S = {bestRect.Width * bestRect.Height:F1}";
                g.DrawString(areaText, this.Font, Brushes.Black,
                    bestRect.X + 5, bestRect.Y + 5);
            }

            // 3. Точки
            foreach (var p in points)
            {
                g.FillEllipse(Brushes.Red, p.X - 3, p.Y - 3, 6, 6);
            }
        }

        private void pbCanvas_Click(object sender, EventArgs e) { }
    }
}