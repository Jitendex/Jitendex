// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, DtoEntityExtensions.cs, is part of Jitendex.
//
// Jitendex is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation,
// either version 3 of the License or (at your option) any later version.
//
// Jitendex is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY,
// without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See the GNU Affero General Public License for more details.
//
// You should have received a copy of the GNU Affero General Public License along with Jitendex.
// If not, see <https://www.gnu.org/licenses/>.

using Jitendex.Data.Tatoeba.Entities;
using Jitendex.Dto.Tatoeba;

namespace Jitendex.Data.Tatoeba.Mappers;

public static class DtoEntityExtensions
{
    public static Example ToExample(this ExampleDto example, int id)
        => new()
        {
            Id = id,
            Text = example.Text,
            Segmentations = example.Segmentations
                .Select((segmentation, order) => segmentation.ToSegmentation(id, order))
                .ToList()
        };

    private static Segmentation ToSegmentation(this SegmentationDto segmentation, int id, int order)
        => new()
        {
            ExampleId = id,
            Order = order,
            TranslationId = segmentation.Translation.Id,
            Tokens = segmentation.Tokens
                .Select((token, tokenOrder) => token.ToToken(id, order, tokenOrder))
                .ToList()
        };

    private static Token ToToken(this TokenDto token, int id, int segOrder, int order)
        => new()
        {
            ExampleId = id,
            SegmentationOrder = segOrder,
            Order = order,
            Headword = token.Headword,
            Reading = token.Reading,
            EntryId = token.EntryId,
            SenseNumber = token.SenseNumber,
            SentenceForm = token.SentenceForm,
            IsPriority = token.IsPriority,
        };
}
