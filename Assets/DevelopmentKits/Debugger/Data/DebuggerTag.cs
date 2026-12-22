using System;

[System.Serializable, Flags]
public enum e_debuggerTag : short {
    none = 0,
    tag_default = 1 << 0,
    tag_1 = 1 << 1,
    tag_2 = 1 << 2,
    tag_3 = 1 << 3,
    tag_4 = 1 << 4,
    tag_5 = 1 << 5,
    tag_6 = 1 << 6,
    tag_7 = 1 << 7,
    tag_8 = 1 << 8,
    tag_9 = 1 << 9,
    tag_10 = 1 << 10,
    tag_11 = 1 << 11,
    tag_12 = 1 << 12,
    tag_13 = 1 << 13,
    tag_14 = 1 << 14,
}