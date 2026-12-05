using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms.DataVisualization.Charting;
using Lab3.Configure.Figure;

namespace Lab3.Configure
{
    public class ConfigureModel
    {
        private int _curveCounter;
        private readonly Chart _projectChart;
        public static Dictionary<int, List<MyPoint>> ReferenceData;
        public static Dictionary<int, List<MyPoint>> AnimatedReferenceData;

        public const string NameCurve = "ProjectCurve";
        public const string NameReferenceData = "ProjectReferenceData";
        public const string NamePolygon = "ProjectPolygon";

        public ConfigureModel(Chart projectChart)
        {
            _curveCounter = 1;
            _projectChart = projectChart;
            ReferenceData = new Dictionary<int, List<MyPoint>>();
            AnimatedReferenceData = new Dictionary<int, List<MyPoint>>();
        }

        private void AddCurve(MyPoint start, MyPoint control, MyPoint end)
        {
            AddSeries($"{NameCurve}{_curveCounter}", SeriesChartType.Line, Color.Black, 2);
            AddSeries($"{NameReferenceData}{_curveCounter}", SeriesChartType.Point, Color.Red, 8, MarkerStyle.Circle);

            AddReferenceData($"{NameReferenceData}{_curveCounter}", start);
            AddReferenceData($"{NameReferenceData}{_curveCounter}", control);
            AddReferenceData($"{NameReferenceData}{_curveCounter}", end);

            ReferenceData[_curveCounter] = new List<MyPoint> { start, control, end };

            PaintCurve(_curveCounter);
            _curveCounter++;
        }

        private void AddSeries(string name, SeriesChartType type, Color color, int size,
            MarkerStyle markerStyle = MarkerStyle.None)
        {
            var series = new Series
            {
                Name = name,
                ChartType = type,
                Color = color
            };


            if (markerStyle == MarkerStyle.None)
            {
                series.BorderWidth = size;
            }
            else
            {
                series.MarkerSize = size;
                series.MarkerStyle = MarkerStyle.Circle;
            }

            _projectChart.Series.Add(series);
        }

        private void AddReferenceData(string seriesName, MyPoint point)
        {
            _projectChart.Series[seriesName].Points.AddXY(point.X, point.Y);
        }

        public void PaintCurve(int index)
        {
            var referenceData = ReferenceData[index];

            var curveSeries = _projectChart.Series[$"{NameCurve}{index}"];
            curveSeries.Points.Clear();

            const int steps = 100;
            for (var i = 0; i <= steps; i++)
            {
                var t = i / (float)steps;
                var interpolated = Interpolate(referenceData[0], referenceData[1], referenceData[2], t);
                curveSeries.Points.AddXY(interpolated.X, interpolated.Y);
            }

            PaintPolygon();
        }

        private static MyPoint Interpolate(MyPoint start, MyPoint control, MyPoint end, float t)
        {
            double startWeight = start.Weight, controlWeight = control.Weight, endWeight = end.Weight;

            var x = ((1 - t) * (1 - t) * startWeight * start.X + 2 * (1 - t) * t * controlWeight * control.X + t * t * endWeight * end.X) /
                    ((1 - t) * (1 - t) * startWeight + 2 * (1 - t) * t * controlWeight + t * t * endWeight);
            var y = ((1 - t) * (1 - t) * startWeight * start.Y + 2 * (1 - t) * t * controlWeight * control.Y + t * t * endWeight * end.Y) /
                    ((1 - t) * (1 - t) * startWeight + 2 * (1 - t) * t * controlWeight + t * t * endWeight);

            return new MyPoint(x, y);
        }

        private void PaintPolygon()
        {
            var polygonSeries = _projectChart.Series.FirstOrDefault(s => s.Name == NamePolygon) ??
                                new Series
                                {
                                    Name = NamePolygon,
                                    ChartType = SeriesChartType.Line,
                                    BorderWidth = 1,
                                    Color = Color.Gray
                                };

            polygonSeries.Points.Clear();
            foreach (var series in _projectChart.Series.Where(s => s.Name.StartsWith(NameReferenceData)))
            {
                foreach (var point in series.Points)
                {
                    polygonSeries.Points.AddXY(point.XValue, point.YValues[0]);
                }

                polygonSeries.Points.AddXY(double.NaN, double.NaN); 
            }

            if (!_projectChart.Series.Contains(polygonSeries))
                _projectChart.Series.Add(polygonSeries);
        }
        
        public Dictionary<int, List<MyPoint>> LoadReferenceDataFromFile(string filePath, bool needAdd = false)
        {
            var loadReferenceData = new Dictionary<int, List<MyPoint>>();
            using (var reader = new StreamReader(filePath))
            {
                string line;
                var curveIndex = 0;

                while ((line = reader.ReadLine()) != null)
                {
                    line = line.Trim();
                    if (line.StartsWith("Крива"))
                    {
                        curveIndex = int.Parse(line.Split(' ')[1].Trim(':'));
                        loadReferenceData[curveIndex] = new List<MyPoint>();
                    }
                    else if (line.StartsWith("Точка"))
                    {
                        var parts = line.Split(new[] { ':', ';' }, StringSplitOptions.RemoveEmptyEntries);

                        var x = float.Parse(parts[1].Split('=')[1].Trim());
                        var y = float.Parse(parts[2].Split('=')[1].Trim());
                        var weight = float.Parse(parts[3].Split('=')[1].Trim());

                        loadReferenceData[curveIndex].Add(new MyPoint(x, y, weight));
                    }
                }
            }

            if (!needAdd) return loadReferenceData;
            
            foreach (var points in loadReferenceData.Values)
            {
                AddCurve(points[0], points[1], points[2]);
            }

            return loadReferenceData;
        }
    }
}