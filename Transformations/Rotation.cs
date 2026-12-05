using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms.DataVisualization.Charting;
using Lab3.Configure;
using Lab3.Configure.Figure;

namespace Lab3.Transformations
{
    public static class Rotation
    {
        public static void DoRotation(Chart projectChart, double rotationX, double rotationY, double rotationAngle)
        {
            var figureSeries = projectChart.Series.Where(series => !series.Name.Contains("Axes")).ToArray();

            var angleRadians = rotationAngle * Math.PI / 180;

            foreach (var series in figureSeries)
            {
                foreach (var point in series.Points)
                {
                    var x = point.XValue;
                    var y = point.YValues[0];

                    var translatedX = x - rotationX;
                    var translatedY = y - rotationY;

                    var rotatedX = translatedX * Math.Cos(angleRadians) - translatedY * Math.Sin(angleRadians);
                    var rotatedY = translatedX * Math.Sin(angleRadians) + translatedY * Math.Cos(angleRadians);

                    point.XValue = rotatedX + rotationX;
                    point.YValues[0] = rotatedY + rotationY;
                }
                
                if (series.Name.StartsWith($"{ConfigureModel.NameReferenceData}"))
                {
                    ConfigureModel.ReferenceData[Convert.ToInt32(series.Name.Replace($"{ConfigureModel.NameReferenceData}", ""))] =
                        new List<MyPoint>
                        {
                            new MyPoint(series.Points[0].XValue, series.Points[0].YValues[0],
                                ConfigureModel.ReferenceData[Convert.ToInt32(series.Name.Replace($"{ConfigureModel.NameReferenceData}", ""))]
                                    [0].Weight),
                            new MyPoint(series.Points[1].XValue, series.Points[1].YValues[0],
                                ConfigureModel.ReferenceData[Convert.ToInt32(series.Name.Replace($"{ConfigureModel.NameReferenceData}", ""))]
                                    [1].Weight),
                            new MyPoint(series.Points[2].XValue, series.Points[2].YValues[0],
                                ConfigureModel.ReferenceData[Convert.ToInt32(series.Name.Replace($"{ConfigureModel.NameReferenceData}", ""))]
                                    [2].Weight)
                        };
            
                }
                
            }
        }
    }
}