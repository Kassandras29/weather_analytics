using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ScottPlot;
using WeatherAnalytics.Database;

using QColors = QuestPDF.Helpers.Colors;

namespace WeatherAnalytics.Services;

public class PdfReportService
{
    private readonly ReportRepository _reportRepository = new();

    public async Task GenerateAsync(DateOnly startDate, DateOnly endDate, string outputPath)
    {
        Console.WriteLine("Формирование PDF-отчета...");

        QuestPDF.Settings.License = LicenseType.Community;

        var summary = await _reportRepository.GetSummaryAsync();
        var cityStatistics = await _reportRepository.GetCityOverallStatisticsAsync();
        var monthlyTemperature = await _reportRepository.GetMonthlyTemperatureAsync();
        var monthlyPrecipitation = await _reportRepository.GetMonthlyPrecipitationAsync();
        var anomalyCounts = await _reportRepository.GetAnomalyCountsByTypeAsync();
        var anomalies = await _reportRepository.GetTopAnomaliesAsync(30);
        var forecasts = await _reportRepository.GetForecastsAsync();

        var chartsDirectory = Path.Combine(AppContext.BaseDirectory, "Charts");

        if (!Directory.Exists(chartsDirectory))
        {
            Directory.CreateDirectory(chartsDirectory);
        }

        var temperatureChartPath = CreateLineChart(
            chartsDirectory,
            "temperature_chart.png",
            monthlyTemperature,
            "Средняя температура по месяцам",
            "Температура, °C");

        var precipitationChartPath = CreateLineChart(
            chartsDirectory,
            "precipitation_chart.png",
            monthlyPrecipitation,
            "Сумма осадков по месяцам",
            "Осадки, мм");

        Document.Create(container =>
        {
            AddTitlePage(container, startDate, endDate, summary);
            AddCityStatisticsPage(container, cityStatistics);
            AddChartsPage(container, temperatureChartPath, precipitationChartPath);
            AddCityComparisonPage(container, cityStatistics);
            AddAnomaliesPage(container, anomalyCounts, anomalies);
            AddForecastPage(container, forecasts);
            AddConclusionPage(container, summary, cityStatistics);
        })
        .GeneratePdf(outputPath);

        Console.WriteLine($"PDF-отчет сформирован: {outputPath}");
    }

    private static void AddTitlePage(
        IDocumentContainer container,
        DateOnly startDate,
        DateOnly endDate,
        ReportSummary summary)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(30);
            page.DefaultTextStyle(x => x.FontSize(11));

            page.Header()
                .Text("Аналитический отчет по метеорологическим данным")
                .SemiBold()
                .FontSize(18);

            page.Content().Column(column =>
            {
                column.Spacing(12);

                column.Item().Text("Общая информация").SemiBold().FontSize(14);

                column.Item().Text($"Период анализа: {startDate:yyyy-MM-dd} — {endDate:yyyy-MM-dd}");
                column.Item().Text("Источник данных: Open-Meteo");
                column.Item().Text("Города: Санкт-Петербург, Пенза, Москва, Казань, Краснодар");

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                    });

                    AddTableHeader(table, "Показатель", "Значение");

                    AddTableRow(table, "Количество городов", summary.CitiesCount.ToString());
                    AddTableRow(table, "Количество погодных записей", summary.WeatherRecordsCount.ToString());
                    AddTableRow(table, "Количество аналитических результатов", summary.AnalyticsResultsCount.ToString());
                    AddTableRow(table, "Количество найденных аномалий", summary.AnomaliesCount.ToString());
                    AddTableRow(table, "Количество прогнозных записей", summary.ForecastsCount.ToString());
                });

                column.Item().Text("Методика анализа").SemiBold().FontSize(14);

                column.Item().Text("Для каждого города рассчитывались средние, минимальные, максимальные и суммарные значения погодных показателей за выбранный период.");
                column.Item().Text("Для анализа динамики использовались помесячные и сезонные агрегированные значения температуры и осадков.");
                column.Item().Text("Аномалии определялись по правилам: отклонение температуры от среднемесячного значения, резкое падение температуры, высокий уровень осадков, сильный ветер и длительные периоды без осадков.");
                column.Item().Text("Прогноз строился на 7 дней вперед на основе скользящего среднего за последние 7 дней и линейного тренда по последним 30 дням.");
            });

            AddFooter(page);
        });
    }

    private static void AddCityStatisticsPage(
        IDocumentContainer container,
        List<CityOverallStatistics> cityStatistics)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(25);
            page.DefaultTextStyle(x => x.FontSize(8));

            page.Header()
                .Text("Таблица аналитических показателей по городам")
                .SemiBold()
                .FontSize(16);

            page.Content().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(1.5f);
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                });

                AddTableHeader(
                    table,
                    "Город",
                    "Ср. темп., °C",
                    "Мин. темп., °C",
                    "Макс. темп., °C",
                    "Осадки, мм",
                    "Влажность, %",
                    "Давление, гПа",
                    "Ветер, м/с");

                foreach (var row in cityStatistics)
                {
                    AddTableRow(
                        table,
                        row.CityName,
                        Format(row.AvgTemperature),
                        Format(row.MinTemperature),
                        Format(row.MaxTemperature),
                        Format(row.TotalPrecipitation),
                        Format(row.AvgHumidity),
                        Format(row.AvgPressure),
                        Format(row.AvgWindSpeed));
                }
            });

            AddFooter(page);
        });
    }

    private static void AddChartsPage(
        IDocumentContainer container,
        string temperatureChartPath,
        string precipitationChartPath)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(30);
            page.DefaultTextStyle(x => x.FontSize(10));

            page.Header()
                .Text("Графики изменения погодных показателей")
                .SemiBold()
                .FontSize(16);

            page.Content().Column(column =>
            {
                column.Spacing(15);

                column.Item().Text("График изменения средней температуры по месяцам.");
                column.Item().Image(temperatureChartPath).FitWidth();

                column.Item().Text("График суммы осадков по месяцам.");
                column.Item().Image(precipitationChartPath).FitWidth();
            });

            AddFooter(page);
        });
    }

    private static void AddCityComparisonPage(
        IDocumentContainer container,
        List<CityOverallStatistics> cityStatistics)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(30);
            page.DefaultTextStyle(x => x.FontSize(10));

            page.Header()
                .Text("Сравнительные диаграммы по городам")
                .SemiBold()
                .FontSize(16);

            page.Content().Column(column =>
            {
                column.Spacing(10);

                column.Item().Text("Сравнение средней температуры по городам").SemiBold();

                var maxTemperature = cityStatistics
                    .Where(x => x.AvgTemperature.HasValue)
                    .Select(x => x.AvgTemperature!.Value)
                    .DefaultIfEmpty(0)
                    .Max();

                foreach (var row in cityStatistics)
                {
                    AddSimpleBar(column, row.CityName, row.AvgTemperature, maxTemperature, "°C");
                }

                column.Item().PaddingTop(15).Text("Сравнение суммы осадков по городам").SemiBold();

                var maxPrecipitation = cityStatistics
                    .Where(x => x.TotalPrecipitation.HasValue)
                    .Select(x => x.TotalPrecipitation!.Value)
                    .DefaultIfEmpty(0)
                    .Max();

                foreach (var row in cityStatistics)
                {
                    AddSimpleBar(column, row.CityName, row.TotalPrecipitation, maxPrecipitation, "мм");
                }
            });

            AddFooter(page);
        });
    }

    private static void AddAnomaliesPage(
        IDocumentContainer container,
        List<AnomalyCountByType> anomalyCounts,
        List<AnomalyReportRow> anomalies)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(25);
            page.DefaultTextStyle(x => x.FontSize(8));

            page.Header()
                .Text("Список найденных аномалий")
                .SemiBold()
                .FontSize(16);

            page.Content().Column(column =>
            {
                column.Spacing(10);

                column.Item().Text("График количества аномалий по типам").SemiBold();

                var maxCount = anomalyCounts
                    .Select(x => x.Count)
                    .DefaultIfEmpty(0)
                    .Max();

                foreach (var row in anomalyCounts)
                {
                    AddCountBar(
                        column,
                        TranslateAnomalyType(row.AnomalyType),
                        row.Count,
                        maxCount);
                }

                column.Item().PaddingTop(10).Text("Таблица количества аномалий по типам").SemiBold();

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                    });

                    AddTableHeader(table, "Тип аномалии", "Количество");

                    foreach (var row in anomalyCounts)
                    {
                        AddTableRow(table, TranslateAnomalyType(row.AnomalyType), row.Count.ToString());
                    }
                });

                column.Item().Text("Примеры найденных аномалий").SemiBold();

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(1.2f);
                        columns.RelativeColumn(1.5f);
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                    });

                    AddTableHeader(
                        table,
                        "Город",
                        "Тип",
                        "Показатель",
                        "Факт",
                        "Ожид.");

                    foreach (var row in anomalies)
                    {
                        AddTableRow(
                            table,
                            row.CityName,
                            TranslateAnomalyType(row.AnomalyType),
                            TranslateMetricNameWithUnit(row.MetricName),
                            Format(row.ActualValue),
                            Format(row.ExpectedValue));
                    }
                });
            });

            AddFooter(page);
        });
    }

    private static void AddForecastPage(
        IDocumentContainer container,
        List<ForecastReportRow> forecasts)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(25);
            page.DefaultTextStyle(x => x.FontSize(8));

            page.Header()
                .Text("Результаты прогнозирования")
                .SemiBold()
                .FontSize(16);

            page.Content().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(1.2f);
                    columns.RelativeColumn(1.5f);
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                });

                AddTableHeader(
                    table,
                    "Город",
                    "Показатель",
                    "Дата",
                    "Прогноз",
                    "Мин.",
                    "Макс.");

                foreach (var row in forecasts)
                {
                    AddTableRow(
                        table,
                        row.CityName,
                        TranslateMetricNameWithUnit(row.MetricName),
                        row.ForecastDate.ToString("yyyy-MM-dd"),
                        Format(row.PredictedValue),
                        Format(row.LowerBound),
                        Format(row.UpperBound));
                }
            });

            AddFooter(page);
        });
    }

    private static void AddConclusionPage(
        IDocumentContainer container,
        ReportSummary summary,
        List<CityOverallStatistics> cityStatistics)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(30);
            page.DefaultTextStyle(x => x.FontSize(11));

            page.Header()
                .Text("Итоговые выводы")
                .SemiBold()
                .FontSize(16);

            page.Content().Column(column =>
            {
                column.Spacing(10);

                var warmestCity = cityStatistics
                    .Where(x => x.AvgTemperature.HasValue)
                    .OrderByDescending(x => x.AvgTemperature)
                    .FirstOrDefault();

                var coldestCity = cityStatistics
                    .Where(x => x.AvgTemperature.HasValue)
                    .OrderBy(x => x.AvgTemperature)
                    .FirstOrDefault();

                var wettestCity = cityStatistics
                    .Where(x => x.TotalPrecipitation.HasValue)
                    .OrderByDescending(x => x.TotalPrecipitation)
                    .FirstOrDefault();

                column.Item().Text($"Всего обработано погодных записей: {summary.WeatherRecordsCount}.");
                column.Item().Text($"Количество найденных аномалий: {summary.AnomaliesCount}.");
                column.Item().Text($"Количество прогнозных записей: {summary.ForecastsCount}.");

                if (warmestCity != null)
                {
                    column.Item().Text($"Самый теплый город по средней температуре: {warmestCity.CityName} ({Format(warmestCity.AvgTemperature)} °C).");
                }

                if (coldestCity != null)
                {
                    column.Item().Text($"Самый холодный город по средней температуре: {coldestCity.CityName} ({Format(coldestCity.AvgTemperature)} °C).");
                }

                if (wettestCity != null)
                {
                    column.Item().Text($"Наибольшее количество осадков зафиксировано в городе: {wettestCity.CityName} ({Format(wettestCity.TotalPrecipitation)} мм).");
                }

                column.Item().Text("Система выполнила загрузку, хранение, аналитическую обработку, выявление аномалий и построение простого прогноза на основе исторических погодных данных.");
            });

            AddFooter(page);
        });
    }

    private static string CreateLineChart(
        string directory,
        string fileName,
        List<MonthlyMetric> data,
        string title,
        string yLabel)
    {
        var path = Path.Combine(directory, fileName);

        var values = data
            .Where(x => x.Value.HasValue)
            .Select(x => (double)x.Value!.Value)
            .ToArray();

        var xs = Enumerable
            .Range(1, values.Length)
            .Select(x => (double)x)
            .ToArray();

        var plot = new Plot();

        plot.Add.Scatter(xs, values);
        plot.Title(title);
        plot.XLabel("Месяцы периода");
        plot.YLabel(yLabel);

        plot.SavePng(path, 900, 450);

        return path;
    }

    private static void AddSimpleBar(
        ColumnDescriptor column,
        string label,
        decimal? value,
        decimal maxValue,
        string unit)
    {
        var safeValue = value ?? 0;
        var percent = maxValue == 0 ? 0 : (float)(safeValue / maxValue);
        var barWidth = Math.Max(1, percent * 280);

        column.Item().Row(row =>
        {
            row.ConstantItem(120).Text(label);

            row.RelativeItem()
                .Height(14)
                .Border(1)
                .BorderColor(QColors.Grey.Lighten2)
                .Background(QColors.Grey.Lighten4)
                .Row(innerRow =>
                {
                    innerRow.ConstantItem(barWidth)
                        .Background(QColors.Blue.Lighten2);

                    innerRow.RelativeItem();
                });

            row.ConstantItem(80)
                .AlignRight()
                .Text($"{Format(value)} {unit}");
        });
    }
    
    private static void AddCountBar(
        ColumnDescriptor column,
        string label,
        long value,
        long maxValue)
    {
        var percent = maxValue == 0 ? 0 : (float)value / maxValue;

        if (percent > 1)
        {
            percent = 1;
        }

        var filledPart = Math.Max(0.001f, percent);
        var emptyPart = Math.Max(0.001f, 1 - percent);

        column.Item().PaddingBottom(4).Row(row =>
        {
            row.RelativeItem(2)
                .Text(label)
                .FontSize(8);

            row.RelativeItem(3)
                .Height(14)
                .Border(1)
                .BorderColor(QColors.Grey.Lighten2)
                .Background(QColors.Grey.Lighten4)
                .Row(innerRow =>
                {
                    innerRow.RelativeItem(filledPart)
                        .Background(QColors.Blue.Lighten2);

                    innerRow.RelativeItem(emptyPart);
                });

            row.ConstantItem(45)
                .AlignRight()
                .Text(value.ToString())
                .FontSize(8);
        });
    }

    private static void AddTableHeader(TableDescriptor table, params string[] headers)
    {
        foreach (var header in headers)
        {
            table.Cell()
                .Element(HeaderCellStyle)
                .Text(header)
                .SemiBold();
        }
    }

    private static void AddTableRow(TableDescriptor table, params string[] values)
    {
        foreach (var value in values)
        {
            table.Cell()
                .Element(CellStyle)
                .Text(value);
        }
    }

    private static IContainer HeaderCellStyle(IContainer container)
    {
        return container
            .Border(1)
            .Background(QColors.Grey.Lighten2)
            .Padding(4);
    }

    private static IContainer CellStyle(IContainer container)
    {
        return container
            .Border(1)
            .BorderColor(QColors.Grey.Lighten2)
            .Padding(4);
    }

    private static void AddFooter(PageDescriptor page)
    {
        page.Footer()
            .AlignCenter()
            .Text(text =>
            {
                text.Span("Страница ");
                text.CurrentPageNumber();
                text.Span(" из ");
                text.TotalPages();
            });
    }

    private static string Format(decimal? value)
    {
        return value.HasValue
            ? value.Value.ToString("0.00")
            : "-";
    }
    
    private static string TranslateMetricName(string metricName)
    {
        return metricName switch
        {
            "temperature" => "Температура",
            "humidity" => "Влажность",
            "pressure" => "Давление",
            "wind_speed" => "Скорость ветра",
            "precipitation" => "Осадки",
            "cloud_cover" => "Облачность",
            "precipitation_probability" => "Вероятность осадков",
            "temperature_trend" => "Температурный тренд",
            _ => metricName
        };
    }

    private static string TranslateAnomalyType(string anomalyType)
    {
        return anomalyType switch
        {
            "low_temperature" => "Аномально низкая температура",
            "high_temperature" => "Аномально высокая температура",
            "sharp_temperature_drop" => "Резкое падение температуры",
            "high_precipitation" => "Сильные осадки",
            "strong_wind" => "Сильный ветер",
            "long_dry_period" => "Длительный период без осадков",
            _ => anomalyType
        };
    }
    
    private static string TranslateMetricNameWithUnit(string metricName)
    {
        var name = TranslateMetricName(metricName);
        var unit = GetUnitByMetricName(metricName);

        return string.IsNullOrWhiteSpace(unit)
            ? name
            : $"{name}, {unit}";
    }

    private static string GetUnitByMetricName(string metricName)
    {
        return metricName switch
        {
            "temperature" => "°C",
            "humidity" => "%",
            "pressure" => "гПа",
            "wind_speed" => "м/с",
            "precipitation" => "мм",
            "cloud_cover" => "%",
            "precipitation_probability" => "%",
            "temperature_trend" => "°C/день",
            _ => ""
        };
    }
}