using System.Drawing;
using System.Windows.Forms.DataVisualization.Charting;

namespace Lab3.Configure
{
    public static class ConfigureChart
    {
        public static void Configure(Chart projectChart, ChartArea projectChartArea)
        {
            projectChartArea.AxisX.MajorGrid.Enabled = true;
            projectChartArea.AxisY.MajorGrid.Enabled = true; 
            
            projectChartArea.AxisX.Minimum = -10;
            projectChartArea.AxisX.Maximum = 90;
            projectChartArea.AxisX.Interval = 10;

            projectChartArea.AxisY.Minimum = -10;
            projectChartArea.AxisY.Maximum = 90;
            projectChartArea.AxisY.Interval = 10;


            var axisX = new Series
            {
                Name = "AxesX",
                ChartType = SeriesChartType.Line,
                BorderWidth = 3,
                Color = Color.Crimson
            };
            axisX.Points.AddXY(-1000, 0);
            axisX.Points.AddXY(1000, 0);
            projectChart.Series.Add(axisX);

            var axisY = new Series
            {
                Name = "AxesY",
                ChartType = SeriesChartType.Line,
                BorderWidth = 3,
                Color = Color.Chartreuse
            };
            axisY.Points.AddXY(0, -1000);
            axisY.Points.AddXY(0, 1000);
            projectChart.Series.Add(axisY);
        }
    }
}