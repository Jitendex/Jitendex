// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, 01-CharacterService.cs, is part of Jitendex.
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

using Jitendex.Data.Home;
using Jitendex.Data.JMdict;
using Jitendex.Process.JMdict.TableRows;
using Jitendex.Process.JMdict.Tables.Kanwa;

namespace Jitendex.Process.JMdict.Services.Kanwa;

internal sealed class CharacterService
(
    JMdictForkContext forkContext,
    HomeContext homeContext,
    CompoundTable compoundTable,
    CompoundReadingTable readingTable,
    CharacterTable characterTable,
    CompoundCharacterTable compoundCharacterTable,
    VariantTypeTable variantTypeTable,
    VariantTable variantTable
)
{
    public void Write()
    {
        WriteCompounds();
        WriteCompoundReadings();
        WriteCharacters();
        WriteCompoundCharacters();
        WriteVariantTypes();
        WriteVariants();
    }

    private void WriteCompounds()
    {
        var rows = homeContext.Compounds
            .Select(static x => new CompoundRow(x.Id, x.Text));

        compoundTable.InsertItems(forkContext, rows);
    }

    private void WriteCompoundReadings()
    {
        var rows = homeContext.CompoundReadings
            .Select(static x => new CompoundReadingRow(x.CompoundId, x.Text));

        readingTable.InsertItems(forkContext, rows);
    }

    private void WriteCharacters()
    {
        var allRunes = homeContext.Characters
            .Select(static x => x.Value)
            .ToHashSet();

        var allKanjiFormTexts = forkContext.KanjiForms
            .Select(static x => x.Text);

        var allCompoundTexts = forkContext.Compounds
            .Select(static x => x.Text);

        foreach (var text in allKanjiFormTexts.Concat(allCompoundTexts))
        {
            foreach (var rune in text.EnumerateRunes())
            {
                allRunes.Add(rune.Value);
            }
        }

        var rows = allRunes.Select(static x => new CharacterRow(x));
        characterTable.InsertItems(forkContext, rows);
    }

    private void WriteCompoundCharacters()
    {
        var rows = new List<CompoundCharacterRow>();

        var compounds = forkContext.Compounds
            .Select(static x => new { x.Id, x.Text });

        foreach (var compound in compounds)
        {
            int i = 0;
            foreach (var rune in compound.Text.EnumerateRunes())
            {
                rows.Add(new(compound.Id, i++, rune.Value));
            }
        }

        compoundCharacterTable.InsertItems(forkContext, rows);
    }

    private void WriteVariantTypes()
    {
        var rows = homeContext.VariantTypes
            .Select(static id => new VariantTypeRow((int)id.Id, id.Name));

        variantTypeTable.InsertItems(forkContext, rows);
    }

    private void WriteVariants()
    {
        var rows = homeContext.Variants
            .Select(static v => new VariantRow(v.CharacterValue, v.VariantValue, (int)v.TypeId));

        variantTable.InsertItems(forkContext, rows);
    }
}
