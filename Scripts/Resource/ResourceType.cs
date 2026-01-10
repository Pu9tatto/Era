using System;

// Основные типы ресурсов и символов
public enum ResourceType
{
    // Ресурсы
    Wood,       // Дерево
    Stone,      // Камень
    Chest,      // Сундук
    Food,       // Еда
    Workers,

    // Не-ресурсы (символы/эффекты)
    Skull,      // Череп
    Knowledge,  // Знание
    Sword,      // Меч
    Shield,     // Щит
    Feather,    // Перо
    Hummer,     // Строительство

    // Специальные
    VictoryPoints  
}

[Serializable]
public struct ResourceAmount
{
    public ResourceType type;
    public int amount;

    public ResourceAmount(ResourceType type, int amount = 1)
    {
        this.type = type;
        this.amount = amount;
    }

    public override string ToString()
    {
        return $"{amount} {type}";
    }
}