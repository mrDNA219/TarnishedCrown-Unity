public enum ItemType { Consumable, Weapon, Armor }

public class Item
{
    public string itemName;
    public ItemType itemType;
    public string description;

    public Item(string itemName, ItemType itemType, string description = "")
    {
        this.itemName = itemName;
        this.itemType = itemType;
        this.description = description;
    }
}
