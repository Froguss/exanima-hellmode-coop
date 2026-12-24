using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

// Patch 3 still embeds several pre-0.9.5 loot models. Base-linked items get
// refreshed by the engine, but unlinked loot templates retain both old keys.
// Change only those fields, before the engine assigns per-campaign item IDs.
internal static class LootModels {
    sealed class Model {
        internal readonly string Label, Old, Current;
        internal readonly int Size;
        internal bool Equipped { get { return Size == 636; } }
        internal int Kind { get { return Equipped ? 0x10101000 : Size == 184 ? 0x10104000 : 0x10100000; } }
        internal Model(string label, string old, string current, int size = 636) {
            Label = label;
            Old = old;
            Current = current;
            Size = size;
        }
    }

    // Steam objdb.rdb entries 0x118, 0x95, 0x0a, 0xd8 and 0x130 respectively.
    static readonly Model Pad = new Model("Gambeson Pad A", "GambesonA", "GambesonBA");
    static readonly Model Layer = new Model("Gambeson Layer A", "GambesonA", "GambesonAB");
    static readonly Model ShortMail = new Model("Mail Shirt SS A", "ChnShirtSS_A", "MailShirtA_SS");
    static readonly Model LongMail = new Model("Mail Shirt LS A", "ChnShirtLS_A", "MailShirtA_LS");
    static readonly Model Dice = new Model("Dice 01", "Dice", "Dice01", 80);
    // Steam's static hammer (0x2d0) substitutes for the removed Hammer03.
    static readonly Model Hammer = new Model("# Hammer03", "Hammer03", "Hammer05", 184);
    static Model Cup(bool goblet, int number) {
        string n = number.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
        return goblet ? new Model("Goblet" + n, "Gblet" + n, "Goblet Iron A" + n, 80)
                      : new Model("Tankard " + n, "Tnkrd" + n, "Tankard Iron A" + n, 80);
    }

    // Each layout is for one specific level in the hash-checked Patch 3 ZIP.
    // Keys within a layout are local template IDs, never generated item IDs.
    sealed class Layout : Dictionary<int, Model> {
        internal readonly int Start;
        internal Layout(int start) { Start = start; }
    }
    static readonly Dictionary<string, Layout> Levels = new Dictionary<string, Layout> {
        {"exanima01.rfc", new Layout(0x80e78) {
            {0x33b, Pad}, {0x360, Layer}, {0x38b, Dice}, {0x429, ShortMail}}},
        {"exanima02.rfc", new Layout(0x63150) {
            {0x3cb, Layer}, {0x3cc, Pad}, {0x3e3, ShortMail}, {0x3e5, LongMail}, {0x40e, Dice},
            {0x3cf, new Model("Greaves Ltr L", "Greaves_L", "GrevsLtrA")},
            {0x3ea, new Model("Greaves Plt L", "Greaves_L", "SplnGrves_A")}}},
        {"exanima03.rfc", new Layout(0x3859c) {{0x3fb, Layer}, {0x41e, LongMail}, {0x452, Hammer}}},
        {"exanima04.rfc", new Layout(0x9ccd0) {{0x150, Layer}}},
        {"exanima07.rfc", new Layout(0x137ca4) {
            {0x24b, Layer}, {0x270, Pad}, {0x2cc, Dice}, {0x36b, LongMail}, {0x36c, ShortMail},
            {0x22a, Cup(true,1)}, {0x22b, Cup(true,2)}, {0x22c, Cup(true,3)},
            {0x22d, Cup(true,4)}, {0x22e, Cup(true,5)}, {0x233, Cup(false,6)},
            {0x234, Cup(false,5)}, {0x235, Cup(false,3)}, {0x33b, Cup(false,4)},
            {0x33c, Cup(false,1)}, {0x3f2, Hammer}, {0x261, new Model("Broom A", "IwBroom", "Broom A01", 184)}}}
    };
    internal static IEnumerable<string> Files { get { return Levels.Keys; } }

    static void Require(bool valid, string file) {
        if (!valid) throw new InvalidDataException("Unexpected loot data in " + file + ". Check Compatibility Patch 3.");
    }
    static int Read(byte[] data, int at) {
        return BitConverter.ToInt32(data, at);
    }
    static readonly char[] NullPadding = { '\0' };
    static string Field(byte[] data, int at) {
        return Encoding.ASCII.GetString(data, at, 16).TrimEnd(NullPadding);
    }

    internal static int Repair(string file, byte[] data, bool from021 = false) {
        Layout layout = Levels[file];
        int start = layout.Start;
        Require(data.Length >= start + 8 && Read(data, start - 8) == 0xdbdb, file);
        int version = Read(data, start);
        Require(version == unchecked((int)0xdbac0d08) || version == unchecked((int)0xdbac0d07), file);
        int length = Read(data, start - 4), table = Read(data, start + 4);
        Require(length >= 8 && length <= data.Length - start && table >= 16 &&
                table % 16 == 0 && table <= length - 8, file);
        var changes = new Dictionary<int, Model>();
        foreach (var item in layout) {
            Model model = item.Value;
            Require(item.Key <= table / 16, file);
            int index = start + 8 + (item.Key - 1) * 16;
            int offset = Read(data, index + 8), size = model.Size;
            Require(Read(data, index) == item.Key && Read(data, index + 4) == model.Kind && Read(data, index + 12) == size &&
                    offset >= 0 && offset <= length - 8 - table - size, file);
            int row = start + 8 + table + offset;
            bool done = from021 && (model == Pad || model == Layer || model == ShortMail || model == LongMail || model == Dice);
            string expected = done ? model.Current : model.Old;
            Require(Field(data, row + 8) == model.Label && Read(data, row + 28) == 0 &&
                    Field(data, row + 40) == expected && (!model.Equipped || Field(data, row + 88) == expected), file);
            if (done) continue;
            changes.Add(row + 40, model);
            if (model.Equipped) {
                changes.Add(row + 88, model);
            }
        }
        foreach (var change in changes)
            Encoding.ASCII.GetBytes(change.Value.Current.PadRight(16, '\0'), 0, 16, data, change.Key);
        return layout.Count;
    }
}
