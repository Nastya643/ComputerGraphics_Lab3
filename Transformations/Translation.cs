using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms.DataVisualization.Charting;
using Lab3.Configure;
using Lab3.Configure.Figure;

namespace Lab3.Transformations
{
    public static class Translation
    {

        public static void DoTranslation(Chart projectChart, double translationX, double translationY)
        {
            var figureSeries = projectChart.Series.Where(series => !series.Name.Contains("Axes")).ToArray();
            
            foreach (var series in figureSeries)
            {
                
                foreach (var point in series.Points)
                {
                    point.XValue += translationX;
                    point.YValues[0] += translationY;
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