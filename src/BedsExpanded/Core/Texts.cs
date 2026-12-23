using ExiledToolkit.Kit;

namespace BedsExpanded.Core;

/// <summary>Every line the mod shows a player, in English and Chinese.</summary>
public static class Texts
{
    /// <summary>A bed's package. {0} is the bed's name.</summary>
    public static readonly Phrase Package = new("{0} Package", "{0}包裹");

    /// <summary>A coloured package. {0} is the dye's colour, {1} the bed's name.</summary>
    public static readonly Phrase DyedPackage = new("{0} {1} Package", "{0}{1}包裹");

    // The unpack lines of every package, plain or coloured. {0} is the package's name.
    public static readonly Phrase Unpack = new("Unpack {0}", "拆封 {0}");
    public static readonly Phrase Unpacking = new("Unpacking {0}...", "拆封 {0}中…");

    public static class Foam
    {
        public static readonly Phrase Name = new("Memory Foam Bed", "记忆棉床");

        public static readonly Phrase Description = new(
            "A thick memory foam mattress on a padded frame. The best sleep you can get.",
            "厚实的记忆棉床垫配软包床架，睡得最好的一张床。");
    }

    public static class Heated
    {
        public static readonly Phrase Name = new("Heated Bed", "电热床");

        public static readonly Phrase Description = new(
            "A steel bed with an electric blanket and a radiator for a headboard. Warms the room while someone sleeps in it, as long as there is power.",
            "铁架床，配有电热毯，床头就是一组暖气片。通电时，有人睡在上面就会给房间供暖。");
    }

    public static class Canopy
    {
        public static readonly Phrase Name = new("Canopy Bed", "四柱床");

        public static readonly Phrase Description = new(
            "A wooden four-poster bed with heavy curtains. A full night's sleep in it lifts your Morale.",
            "挂着厚帘子的实木四柱床。睡满一觉能提升心态。");
    }

    /// <summary>The game's eight dye colours, as its coloured packages name them.</summary>
    public static class DyeColours
    {
        public static readonly Phrase SageGreen = new("Sage Green", "鼠尾草绿");
        public static readonly Phrase Terracotta = new("Terracotta", "陶土橙");
        public static readonly Phrase CreamYellow = new("Cream Yellow", "奶油黄");
        public static readonly Phrase DuskBlue = new("Dusk Blue", "暮蓝");
        public static readonly Phrase CherryBlossom = new("Cherry Blossom", "樱花粉");
        public static readonly Phrase OatWhite = new("Oat White", "燕麦白");
        public static readonly Phrase MistPurple = new("Mist Purple", "雾紫");
        public static readonly Phrase OchreRed = new("Ochre Red", "赭红");
    }

    /// <summary>Why a list of item id:count pairs cannot be read. Each fills a slot in a line below.</summary>
    public static class ListProblems
    {
        public static readonly Phrase Empty = new("it lists no materials", "清单里没有材料");

        /// <summary>{0} is the pair as written.</summary>
        public static readonly Phrase NotAPair = new("'{0}' is not written as item id:count", "「{0}」没有写成「物品编号:数量」");

        /// <summary>{0} is the pair as written, {1} the most of one material.</summary>
        public static readonly Phrase OutOfRange = new("'{0}' needs an item id above 0 and a count from 1 to {1}", "「{0}」的物品编号要大于 0，数量要在 1 到 {1} 之间");

        /// <summary>{0} is the item id, {1} how many the list has in all, {2} the most of one material.</summary>
        public static readonly Phrase TooManyOfOne = new("item {0} is listed {1} times, more than {2}", "物品 {0} 一共列了 {1} 个，超过了 {2} 个");

        /// <summary>{0} is how many different materials the list has, {1} the most a recipe can show.</summary>
        public static readonly Phrase TooManyKinds = new("it lists {0} different materials, more than the {1} a recipe can show", "清单里有 {0} 种材料，超过了配方能显示的 {1} 种");
    }

    /// <summary>Mod Manager's notes on a bed's Materials setting when the bed can't use the list.</summary>
    public static class MaterialsNotes
    {
        public static readonly Phrase Empty = new("The list is empty, so the bed keeps its default materials.", "材料清单是空的，这张床会改用默认材料。");

        /// <summary>{0} is why, from <see cref="ListProblems"/>.</summary>
        public static readonly Phrase Unreadable = new("The list cannot be read ({0}), so the bed keeps its default materials.", "这份清单无法读取（{0}），这张床会改用默认材料。");

        /// <summary>{0} is the item id.</summary>
        public static readonly Phrase NoSuchItem = new("The game has no item {0}, so the bed keeps its default materials.", "游戏里没有物品 {0}，这张床会改用默认材料。");

        public static readonly Phrase Dye = new(
            "A dye cannot be one of the materials: picking a colour adds one when crafting, so the bed keeps its default materials.",
            "染料不能作为材料：制作时选颜色会自动加上一份。这张床会改用默认材料。");

        /// <summary>{0} is what the other recipe makes.</summary>
        public static readonly Phrase RecipeUses = new(
            "The game's {0} recipe takes exactly these materials. Two recipes cannot take the same materials, so this bed keeps its default materials.",
            "游戏里{0}的配方用的正是这些材料。两个配方不能用完全相同的材料，这张床会改用默认材料。");

        public static readonly Phrase SomeRecipeUses = new(
            "A recipe the game already has takes exactly these materials. Two recipes cannot take the same materials, so this bed keeps its default materials.",
            "游戏里已有配方用的正是这些材料。两个配方不能用完全相同的材料，这张床会改用默认材料。");

        /// <summary>{0} is the other bed.</summary>
        public static readonly Phrase OtherDefault = new(
            "These are the {0}'s default materials, which it keeps in case its own list cannot be used. Two recipes cannot take the same materials, so this bed keeps its default materials.",
            "这是{0}的默认材料，要留给它备用。两个配方不能用完全相同的材料，这张床会改用默认材料。");

        /// <summary>{0} is the other bed.</summary>
        public static readonly Phrase OtherUses = new(
            "The {0} already takes exactly these materials. Two recipes cannot take the same materials, so this bed keeps its default materials.",
            "{0}已经用了完全相同的材料。两个配方不能用完全相同的材料，这张床会改用默认材料。");
    }

    /// <summary>Mod Manager's notes on a bed's Returns setting.</summary>
    public static class ReturnsNotes
    {
        /// <summary>{0} is why, from <see cref="ListProblems"/>.</summary>
        public static readonly Phrase Unreadable = new("The list cannot be read ({0}), so taking the bed down gives back its Return percent share.", "这份清单无法读取（{0}），拆除时改按「Return percent」返还。");

        /// <summary>{0} is the item id.</summary>
        public static readonly Phrase NoSuchItem = new("The game has no item {0}, so taking the bed down gives back its Return percent share.", "游戏里没有物品 {0}，拆除时改按「Return percent」返还。");

        /// <summary>Under a blank Returns. {0} is the Return percent.</summary>
        public static readonly Phrase Blank = new("Follows Return percent: {0}% of the materials.", "按「Return percent」返还材料的 {0}%。");
    }
}
