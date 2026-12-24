// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using ComicReaderUWP.Core.Database.SqlHelpers;

namespace ComicReaderUWP.Core.Expressions.Filter.Sql;

public interface ISQLCommandProvider
{
    ICondition CreateVariableCondition(IReadOnlyList<string> path);

    ICondition CreateListCondition(List<VariableOrValue> path);

    ICondition CreateComparisonCondition(VariableOrValue left, VariableOrValue right, ComparisonTypeEnum comparisonType);

    ICondition CreateInCondition(List<VariableOrValue> left, List<VariableOrValue> right);
}
