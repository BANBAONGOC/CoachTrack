namespace CoachTracker.DTOs.Responses;

/// <summary>Số liệu của 1 Job trong 1 tháng.</summary>
public class JobMonthStatDto
{
    public string JobCode { get; set; } = string.Empty;
    public int Done { get; set; }
    public int Planned { get; set; }
    public int OverduePlanned { get; set; }
    public int Off { get; set; }
    public int Swapped { get; set; }
    public double Hours { get; set; }
    public decimal Earned { get; set; }      // Làm ra = các ca đã dạy × đơn giá
    public decimal Received { get; set; }    // Thực nhận trong tháng (theo ngày nhận tiền)
}

/// <summary>Số liệu 1 tháng.</summary>
public class MonthStatDto
{
    public int Month { get; set; }
    public string MonthKey { get; set; } = string.Empty;
    public int Done { get; set; }
    public int Planned { get; set; }         // Ca chưa dạy (kể cả sắp tới)
    public int OverduePlanned { get; set; }  // Ca đã qua ngày mà chưa tích
    public int Off { get; set; }
    public int Swapped { get; set; }
    public double Hours { get; set; }
    public decimal Earned { get; set; }
    public decimal PlannedValue { get; set; } // Tiền dự kiến của các ca chưa dạy
    public decimal Received { get; set; }
    public int TeachingDays { get; set; }     // Số ngày có dạy
    public int[] WeekdayDone { get; set; } = new int[7];        // T2..CN
    public decimal[] WeekdayEarned { get; set; } = new decimal[7];
    public List<JobMonthStatDto> Jobs { get; set; } = new();
}

public class StatsJobDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#3b78e7";
    public string PaymentType { get; set; } = "POSTPAID";
}

public class StatsYearResponse
{
    public int Year { get; set; }
    public string Today { get; set; } = string.Empty;   // yyyy-MM-dd theo giờ VN
    public List<int> Years { get; set; } = new();       // Các năm có dữ liệu
    public List<StatsJobDto> Jobs { get; set; } = new();
    public List<MonthStatDto> Months { get; set; } = new();
}
