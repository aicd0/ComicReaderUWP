// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

namespace ComicReaderUWP.Data.Models.Misc;

internal enum ViewTypeEnum
{
    Large,
    Medium,
}

internal static class ViewTypeEnumExt
{
    public const string VIEW_TYPE_LARGE = "Large";
    public const string VIEW_TYPE_MEDIUM = "Medium";

    public static string ViewTypeToString(ViewTypeEnum value)
    {
        return value switch
        {
            ViewTypeEnum.Large => VIEW_TYPE_LARGE,
            ViewTypeEnum.Medium => VIEW_TYPE_MEDIUM,
            _ => VIEW_TYPE_LARGE,
        };
    }

    public static ViewTypeEnum StringToViewType(string? value)
    {
        return value switch
        {
            VIEW_TYPE_LARGE => ViewTypeEnum.Large,
            VIEW_TYPE_MEDIUM => ViewTypeEnum.Medium,
            _ => ViewTypeEnum.Large,
        };
    }
}
