namespace HotelPreopenSystem.Core.Enums;

public enum TaskStatus
{
    Pending = 0,        // 待开始
    InProgress = 1,     // 进行中
    Completed = 2,      // 已完成
    Overdue = 3,        // 已逾期
    Blocked = 4         // 被阻塞
}
