using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms.DataVisualization.Charting;
using System.Windows.Threading;
using Lab3.Configure;
using Lab3.Configure.Figure;
using Lab3.Transformations;
using MessageBox = System.Windows.MessageBox;
using MouseEventArgs = System.Windows.Forms.MouseEventArgs;

namespace Lab3
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow
    {
        private ConfigureModel _model;
        private DataPoint _selectedPoint;
        private Series _selectedSeries;
        private Series _selectedCurve;

        private DispatcherTimer _animationTimer;
        private int _animationSteps;
        private int _currentStep;

        public MainWindow()
        {
            InitializeComponent();
            ProjectChart.MouseDown += ProjectChart_OnMouseDown;
            ProjectChart.MouseMove += ProjectChart_OnMouseMove;
            ProjectChart.MouseUp += ProjectChart_OnMouseUp;
            ProjectChart.MouseDoubleClick += ProjectChart_OnMouseDoubleClick;

            ConfigureChart.Configure(ProjectChart, ProjectChartArea);

            _model = new ConfigureModel(ProjectChart);

            _model.LoadReferenceDataFromFile("C:\\Users\\Nastya\\Desktop\\геом\\Lab3\\FigureData.txt", true);
            ConfigureModel.AnimatedReferenceData = _model.LoadReferenceDataFromFile("C:\\Users\\Nastya\\Desktop\\геом\\Lab3\\FigureAnimatedData.txt");            
            
            
            using (StreamWriter writer = new StreamWriter("C:\\Users\\Nastya\\Desktop\\геом\\Lab3\\Points.txt"))            {
                foreach (var series in ProjectChart.Series)
                {
                    if (series.Name.StartsWith(ConfigureModel.NameCurve))
                    {
                        writer.WriteLine($"Curve: {series.Name}");
                        foreach (var point in series.Points)
                        {
                            writer.WriteLine($"X: {point.XValue}; Y: {point.YValues[0]}");
                        }
            
                        writer.WriteLine(); // Порожній рядок між кривими
                    }
                }
            }
        }

        private void OnTransformationTypeChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!(TransformationTypeListBox.SelectedItem is ListBoxItem selectedItem)) return;
            var transformationType = selectedItem.Content.ToString();

            ChangePanel.Visibility = Visibility.Collapsed;
            EuclideanPanel.Visibility = Visibility.Collapsed;
            AnimationPanel.Visibility = Visibility.Collapsed;

            switch (transformationType)
            {
                case "Зміна параметру і розміру":
                    ChangePanel.Visibility = Visibility.Visible;
                    break;
                case "Евклідові":
                    EuclideanPanel.Visibility = Visibility.Visible;
                    break;
                case "Анімація":
                    AnimationPanel.Visibility = Visibility.Visible;
                    break;
            }
        }

        private void ProjectChart_OnMouseDoubleClick(object sender, MouseEventArgs e)
        {
            Series series = null;
            double minDistance = 10;

            foreach (var s in ProjectChart.Series)
            {
                if (!s.Enabled) continue;

                foreach (var point in s.Points)
                {
                    double px = ProjectChartArea.AxisX.ValueToPixelPosition(point.XValue);
                    double py = ProjectChartArea.AxisY.ValueToPixelPosition(point.YValues[0]);

                    double distance = Math.Sqrt(
                        Math.Pow(px - e.X, 2) +
                        Math.Pow(py - e.Y, 2));

                    if (distance < minDistance)
                    {
                        minDistance = distance;
                        series = s;
                    }
                }
            }

            if (series == null) return;

            if (series.Name.StartsWith(ConfigureModel.NameCurve))
            {
                var currentWeight =
                    ConfigureModel.ReferenceData[Convert.ToInt32(series.Name.Replace(ConfigureModel.NameCurve, ""))][1]
                        .Weight;

                WeightTextBox.IsEnabled = true;
                WeightTextBox.Text = currentWeight.ToString(CultureInfo.InvariantCulture);
                WeightTextBox.Focus();

                _selectedCurve = series;
            }
            else
            {
                var positionX = ProjectChartArea.AxisX.PixelPositionToValue(e.X);
                var positionY = ProjectChartArea.AxisY.PixelPositionToValue(e.Y);

                var tolerance = (Math.Abs(ProjectChartArea.AxisX.Minimum) + Math.Abs(ProjectChartArea.AxisX.Maximum)) /
                                200;
                foreach (var ser in ProjectChart.Series)
                {
                    if (ser.ChartType != SeriesChartType.Point ||
                        !ser.Name.StartsWith(ConfigureModel.NameReferenceData)) continue;

                    for (int i = 0; i < ser.Points.Count; i++)
                    {
                        if (i == 1)
                        {
                            continue;
                        }

                        var distance = Math.Sqrt(
                            Math.Pow(ser.Points[i].XValue - positionX, 2) +
                            Math.Pow(ser.Points[i].YValues[0] - positionY, 2)
                        );

                        if (!(distance <= tolerance)) continue;
                        ser.Points[i].Color = ser.Points[i].Color == Color.Lime ? Color.Red : Color.Lime;
                    }
                }
            }
        }

        private void ProjectChart_OnMouseDown(object sender, MouseEventArgs e)
        {
            var xValue = ProjectChartArea.AxisX.PixelPositionToValue(e.X);
            var yValue = ProjectChartArea.AxisY.PixelPositionToValue(e.Y);

            var tolerance = (Math.Abs(ProjectChartArea.AxisX.Minimum) + Math.Abs(ProjectChartArea.AxisX.Maximum)) / 200;
            foreach (var series in ProjectChart.Series)
            {
                if (series.ChartType != SeriesChartType.Point ||
                    !series.Name.StartsWith(ConfigureModel.NameReferenceData)) continue;
                foreach (var point in series.Points)
                {
                    var distance = Math.Sqrt(
                        Math.Pow(point.XValue - xValue, 2) +
                        Math.Pow(point.YValues[0] - yValue, 2)
                    );

                    if (!(distance <= tolerance)) continue;
                    _selectedPoint = point;
                    _selectedSeries = series;
                    return;
                }
            }
        }


        private void ProjectChart_OnMouseMove(object sender, MouseEventArgs e)
        {
            if (_selectedPoint == null || _selectedSeries == null) return;

            var indexInSeries = -1;
            for (int i = 0; i < _selectedSeries.Points.Count; i++)
            {
                var point = _selectedSeries.Points[i];

                if (Math.Abs(point.XValue - _selectedPoint.XValue) < 1e-5 &&
                    Math.Abs(point.YValues[0] - _selectedPoint.YValues[0]) < 1e-5)
                {
                    indexInSeries = i;
                    break;
                }
            }

            var positionX = ProjectChartArea.AxisX.PixelPositionToValue(e.X);
            var positionY = ProjectChartArea.AxisY.PixelPositionToValue(e.Y);

            var preMovePositionX = _selectedPoint.XValue;
            var preMovePositionY = _selectedPoint.YValues[0];

            _selectedPoint.XValue = positionX;
            _selectedPoint.YValues[0] = positionY;


            if (_selectedSeries.Name.StartsWith(ConfigureModel.NameReferenceData))
            {
                var index = int.Parse(_selectedSeries.Name.Replace(ConfigureModel.NameReferenceData, ""));

                ConfigureModel.ReferenceData[index] = new List<MyPoint>
                {
                    new MyPoint(_selectedSeries.Points[0].XValue, _selectedSeries.Points[0].YValues[0],
                        ConfigureModel.ReferenceData[index][0].Weight),
                    new MyPoint(_selectedSeries.Points[1].XValue, _selectedSeries.Points[1].YValues[0],
                        ConfigureModel.ReferenceData[index][1].Weight),
                    new MyPoint(_selectedSeries.Points[2].XValue, _selectedSeries.Points[2].YValues[0],
                        ConfigureModel.ReferenceData[index][2].Weight)
                };

                _model.PaintCurve(index);
            }


            if (indexInSeries != 1)
            {
                foreach (var series in ProjectChart.Series)
                {
                    if (!series.Name.StartsWith(ConfigureModel.NameReferenceData) ||
                        Equals(series, _selectedSeries)) continue;
                    for (var i = 0; i < series.Points.Count; i++)
                    {
                        if (i == 1)
                        {
                            continue;
                        }

                        var point = series.Points[i];

                        if (!(Math.Abs(point.XValue - preMovePositionX) < 1e-5) ||
                            !(Math.Abs(point.YValues[0] - preMovePositionY) < 1e-5)) continue;

                        point.XValue = positionX;
                        point.YValues[0] = positionY;

                        var neighborIndex = int.Parse(series.Name.Replace(ConfigureModel.NameReferenceData, ""));
                        ConfigureModel.ReferenceData[neighborIndex] = new List<MyPoint>
                        {
                            new MyPoint(series.Points[0].XValue, series.Points[0].YValues[0],
                                ConfigureModel.ReferenceData[neighborIndex][0].Weight),
                            new MyPoint(series.Points[1].XValue, series.Points[1].YValues[0],
                                ConfigureModel.ReferenceData[neighborIndex][1].Weight),
                            new MyPoint(series.Points[2].XValue, series.Points[2].YValues[0],
                                ConfigureModel.ReferenceData[neighborIndex][2].Weight)
                        };
                        _model.PaintCurve(neighborIndex);
                    }
                }
            }
            else
            {
                for (var i = 0; i < _selectedSeries.Points.Count; i++)
                {
                    if (i == 1)
                    {
                        continue;
                    }

                    if (_selectedSeries.Points[i].Color != Color.Lime) continue;

                    var commons = ProjectChart.Series.Where(series =>
                            series.Name.StartsWith(ConfigureModel.NameReferenceData) &&
                            !series.Equals(_selectedSeries) && (
                                Math.Abs(series.Points[0].XValue - _selectedSeries.Points[i].XValue) < 1e-5 &&
                                Math.Abs(series.Points[0].YValues[0] - _selectedSeries.Points[i].YValues[0]) <
                                1e-5 ||
                                Math.Abs(series.Points[2].XValue - _selectedSeries.Points[i].XValue) < 1e-5 &&
                                Math.Abs(series.Points[2].YValues[0] - _selectedSeries.Points[i].YValues[0]) <
                                1e-5))
                        .ToList();

                    foreach (var common in commons)
                    {
                        var commonPointX = _selectedSeries.Points[i].XValue;
                        var commonPointY = _selectedSeries.Points[i].YValues[0];

                        var tangentX = commonPointX - positionX;
                        var tangentY = commonPointY - positionY;
                        var tangentLen =
                            Math.Sqrt(tangentX * tangentX + tangentY * tangentY);


                        if (tangentLen > 0)
                        {
                            tangentX /= tangentLen;
                            tangentY /= tangentLen;

                            var distanceToSharedPoint = Math.Sqrt(
                                Math.Pow(common.Points[1].XValue - commonPointX, 2) +
                                Math.Pow(common.Points[1].YValues[0] - commonPointY, 2)
                            );

                            common.Points[1].XValue =
                                commonPointX + tangentX * distanceToSharedPoint;
                            common.Points[1].YValues[0] =
                                commonPointY + tangentY * distanceToSharedPoint;
                        }

                        var commonIndex = int.Parse(common.Name.Replace(ConfigureModel.NameReferenceData, ""));
                        ConfigureModel.ReferenceData[commonIndex] = new List<MyPoint>
                        {
                            new MyPoint(common.Points[0].XValue, common.Points[0].YValues[0],
                                ConfigureModel.ReferenceData[commonIndex][0].Weight),
                            new MyPoint(common.Points[1].XValue, common.Points[1].YValues[0],
                                ConfigureModel.ReferenceData[commonIndex][1].Weight),
                            new MyPoint(common.Points[2].XValue, common.Points[2].YValues[0],
                                ConfigureModel.ReferenceData[commonIndex][2].Weight)
                        };
                        _model.PaintCurve(commonIndex);
                    }
                }
            }
        }


        private void ProjectChart_OnMouseUp(object sender, MouseEventArgs e)
        {
            _selectedPoint = null;
            _selectedSeries = null;
        }

        private void ShowPolygonCheckBox_OnChecked(object sender, RoutedEventArgs e)
        {
            if (ProjectChart is null)
            {
                return;
            }

            var polygon = ProjectChart.Series.FindByName(ConfigureModel.NamePolygon);
            if (polygon != null)
                if (ShowPolygonCheckBox.IsChecked != null)
                    polygon.Enabled = (bool)ShowPolygonCheckBox.IsChecked;

            var referenceData = ProjectChart.Series.Where(s => s.Name.StartsWith(ConfigureModel.NameReferenceData))
                .ToList();
            foreach (var variable in referenceData.Where(variable => ShowPolygonCheckBox.IsChecked != null))
            {
                if (ShowPolygonCheckBox.IsChecked != null) variable.Enabled = (bool)ShowPolygonCheckBox.IsChecked;
            }
        }

        private void UpdateWeightButton_Click(object sender, RoutedEventArgs e)
        {
            if (float.TryParse(WeightTextBox.Text, out var newWeight))
            {
                var index = Convert.ToInt32(_selectedCurve.Name.Replace(ConfigureModel.NameCurve, ""));
                ConfigureModel.ReferenceData[Convert.ToInt32(_selectedCurve.Name.Replace(ConfigureModel.NameCurve, ""))]
                    [1].Weight = newWeight;

                _model.PaintCurve(index);
            }
            else
            {
                MessageBox.Show("Введіть коректне значення ваги.", "Помилка", MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }


        private void ChangeDisplayButton_OnClick(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!double.TryParse(MinimumTextBox.Text, out double min))
                {
                    MessageBox.Show("Неправильний формат для Мінімум. Введіть число.", "Помилка вводу",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (!double.TryParse(MaximumTextBox.Text, out double max))
                {
                    MessageBox.Show("Неправильний формат для Максимум. Введіть число.", "Помилка вводу",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (min >= max)
                {
                    MessageBox.Show("Мінімум  повинен бути меншим за Максимум.", "Помилка вводу",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                ProjectChartArea.AxisX.Minimum = min;
                ProjectChartArea.AxisX.Maximum = max;
                ProjectChartArea.AxisX.Interval = (max - min) / 10;

                ProjectChartArea.AxisY.Minimum = min;
                ProjectChartArea.AxisY.Maximum = max;
                ProjectChartArea.AxisY.Interval = (max - min) / 10;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Сталася помилка: {ex.Message}", "Помилка", MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }


        private void ClearButton_OnClick(object sender, RoutedEventArgs e)
        {
            ProjectChart.Series.Clear();
            ConfigureChart.Configure(ProjectChart, ProjectChartArea);

            _model = new ConfigureModel(ProjectChart);

            _model.LoadReferenceDataFromFile("C:\\Users\\Nastya\\Desktop\\геом\\Lab3\\FigureData.txt", true);
        }


        private void TranslationButton_OnClick(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!double.TryParse(TranslationXTextBox.Text, out double translationX))
                {
                    MessageBox.Show("Неправильний формат для параметра Зсув X. Введіть число.", "Помилка вводу",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (!double.TryParse(TranslationYTextBox.Text, out double translationY))
                {
                    MessageBox.Show("Неправильний формат для параметра Зсув Y. Введіть число.", "Помилка вводу",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                Translation.DoTranslation(ProjectChart, translationX, translationY);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Сталася помилка: {ex.Message}", "Помилка", MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void RotationButton_OnClick(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!double.TryParse(RotationXTextBox.Text, out double rotationX))
                {
                    MessageBox.Show("Неправильний формат для параметра Центр X. Введіть число.", "Помилка вводу",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (!double.TryParse(RotationYTextBox.Text, out double rotationY))
                {
                    MessageBox.Show("Неправильний формат для параметра Центр Y. Введіть число.", "Помилка вводу",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (!double.TryParse(RotationAngleTextBox.Text, out double rotationAngle))
                {
                    MessageBox.Show("Неправильний формат для параметра Кут. Введіть число.", "Помилка вводу",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                Rotation.DoRotation(ProjectChart, rotationX, rotationY, rotationAngle);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Сталася помилка: {ex.Message}", "Помилка", MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }


        private void AnimateToFigure1Button_Click(object sender, RoutedEventArgs e)
        {
            StartAnimationToLoadedFigure(() =>
            {
                AnimateToFigure1Button.IsEnabled = false;
                AnimateToFigure2Button.IsEnabled = true;
            });
        }

        private void AnimateToFigure2Button_Click(object sender, RoutedEventArgs e)
        {
            StartAnimationToLoadedFigure(() =>
            {
                AnimateToFigure2Button.IsEnabled = false;
                AnimateToFigure1Button.IsEnabled = true;
            });
        }


        private void StartAnimationToLoadedFigure(Action onComplete = null)
        {
            _animationSteps = 50;
            if (int.TryParse(StepsTextBox.Text, out int steps))
            {
                _animationSteps = steps;
            }

            AnimateToFigure2Button.IsEnabled = false;
            AnimateToFigure1Button.IsEnabled = false;

            _currentStep = 0;
            _animationTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(50)
            };
            _animationTimer.Tick += (s, e) =>
            {
                AnimateStepToFigure(ConfigureModel.AnimatedReferenceData);

                if (_currentStep < _animationSteps) return;
                _animationTimer.Stop();

                onComplete?.Invoke();

                if (AnimateToFigure1Button.IsEnabled == false)
                {
                    ConfigureModel.AnimatedReferenceData =
                        _model.LoadReferenceDataFromFile(
                            "C:\\Users\\Nastya\\Desktop\\геом\\Lab3\\FigureAnimatedData.txt");                }
                else
                {
                    ConfigureModel.AnimatedReferenceData =
                        _model.LoadReferenceDataFromFile(
                            "C:\\Users\\Nastya\\Desktop\\геом\\Lab3\\FigureData.txt");                }
            };
            _animationTimer.Start();
        }

        private void AnimateStepToFigure(Dictionary<int, List<MyPoint>> targetPoints)
        {
            if (_currentStep >= _animationSteps)
            {
                _animationTimer.Stop();
                return;
            }

            var curveKeys = ConfigureModel.ReferenceData.Keys.ToList();

            foreach (var curveIndex in curveKeys)
            {
                if (!targetPoints.ContainsKey(curveIndex))
                    continue;
                var updatedPoints = new List<MyPoint>();

                for (var i = 0; i < ConfigureModel.ReferenceData[curveIndex].Count; i++)
                {
                    var currentPoint = ConfigureModel.ReferenceData[curveIndex][i];
                    var targetPoint = targetPoints[curveIndex][i];

                    currentPoint.X = Lerp(currentPoint.X, targetPoint.X, (float)_currentStep / _animationSteps);
                    currentPoint.Y = Lerp(currentPoint.Y, targetPoint.Y, (float)_currentStep / _animationSteps);
                    currentPoint.Weight = Lerp(currentPoint.Weight, targetPoint.Weight,
                        (float)_currentStep / _animationSteps);

                    updatedPoints.Add(new MyPoint(currentPoint.X, currentPoint.Y, currentPoint.Weight));
                }

                ConfigureModel.ReferenceData[curveIndex] = updatedPoints;

                var referenceData = ProjectChart.Series[$"{ConfigureModel.NameReferenceData}{curveIndex}"];
                referenceData.Points.Clear();
                foreach (var point in updatedPoints)
                {
                    referenceData.Points.AddXY(point.X, point.Y);
                }

                _model.PaintCurve(curveIndex);
            }

            _currentStep++;
        }


        private static double Lerp(double start, double end, double t)
        {
            return start + t * (end - start);
        }
    }
}