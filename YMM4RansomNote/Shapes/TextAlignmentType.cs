using System.ComponentModel.DataAnnotations;

namespace YMM4RansomNote.Shapes;

public enum TextAlignmentType
{
    [Display(Name = "左揃え")]
    Left,

    [Display(Name = "中央揃え")]
    Center,

    [Display(Name = "右揃え")]
    Right,
}
