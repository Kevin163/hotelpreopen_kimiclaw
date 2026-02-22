namespace HotelPreopenSystem.Core.Enums;

public enum DependencyType
{
    FinishToStart = 0,  // 完成-开始 (FS) - 最常见
    StartToStart = 1,   // 开始-开始 (SS)
    FinishToFinish = 2, // 完成-完成 (FF)
    StartToFinish = 3   // 开始-完成 (SF) - 很少见
}
