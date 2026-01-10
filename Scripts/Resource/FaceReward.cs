using System.Linq;
using System.Text;
using UnityEngine;

[System.Serializable]
public class FaceReward
{
    public ResourceAmount[] rewards;

    public FaceReward(params ResourceAmount[] rewards)
    {
        this.rewards = rewards ?? new ResourceAmount[0];
    }

    // Пустая награда (для инициализации)
    public static FaceReward Empty => new FaceReward();

    // Проверка на наличие определенного типа ресурса
    public bool Contains(ResourceType type)
    {
        return rewards.Any(r => r.type == type);
    }

    // Получить количество определенного ресурса
    public int GetAmount(ResourceType type)
    {
        var resource = rewards.FirstOrDefault(r => r.type == type);
        return resource.amount;
    }

    // Генерация читаемого имени для отладки
    public string GetDisplayName()
    {
        if (rewards == null || rewards.Length == 0)
            return "Пусто";

        if (rewards.Length == 1)
            return rewards[0].ToString();

        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < rewards.Length; i++)
        {
            sb.Append(rewards[i].ToString());
            if (i < rewards.Length - 1)
                sb.Append(" + ");
        }
        return sb.ToString();
    }

    // Получить цвет для отображения (основной ресурс)
    public Color GetDisplayColor()
    {
        if (rewards == null || rewards.Length == 0)
            return Color.gray;

        // Возвращаем цвет первого ресурса
        return GetColorForResourceType(rewards[0].type);
    }

    private Color GetColorForResourceType(ResourceType type)
    {
        // Можно вынести в отдельный сервис
        return type switch
        {
            ResourceType.Wood => new Color(0.55f, 0.27f, 0.07f), // Коричневый
            ResourceType.Stone => Color.gray,
            ResourceType.Chest => new Color(1f, 0.84f, 0f), // Золотой
            ResourceType.Food => Color.green,
            ResourceType.Skull => Color.black,
            ResourceType.Knowledge => Color.blue,
            ResourceType.Sword => Color.red,
            ResourceType.Shield => Color.cyan,
            ResourceType.Feather => Color.magenta,
            ResourceType.VictoryPoints => Color.yellow,
            _ => Color.white
        };
    }
}