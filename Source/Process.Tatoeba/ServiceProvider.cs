// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, ServiceProvider.cs, is part of Jitendex.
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
using Jitendex.Data.Tatoeba;
using Jitendex.Process.Tatoeba.Services;
using Jitendex.Process.Tatoeba.Services.Patching;
using Jitendex.Process.Tatoeba.Services.Patching.Helpers;
using Jitendex.Process.Tatoeba.Tables;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Jitendex.Process.Tatoeba;

internal static class ServiceProvider
{
    public static Service GetService() => new ServiceCollection()
        .AddTransient<Service>()

        // Databases
        .AddDbContext<HomeContext>()
        .AddDbContext<JMdictForkContext>()
        .AddDbContext<TatoebaContext>()
        .AddDbContext<TatoebaForkContext>()

        // Services
        .AddTransient<DatabaseCopyService>()
        .AddTransient<TatoebaPatchDateChecker>()
        .AddTransient<TatoebaPatchRebaser>()
        .AddTransient<TatoebaPatchGatherer>()
        .AddTransient<TatoebaRevisionSquasher>()
        .AddTransient<TatoebaPatchService>()
        .AddTransient<EntryLinkService>()
        .AddTransient<JMdictDataService>()
        .AddTransient<ExampleFuriganaService>()
        .AddTransient<TokenHighlightService>()

        // Tables
        .AddTransient<EntryLinkTable>()
        .AddTransient<ExampleFuriganaTable>()
        .AddTransient<TokenHighlightTable>()

        // Logging
        .AddLogging(static builder =>
            builder.AddSimpleConsole(static options =>
            {
                options.IncludeScopes = true;
                options.SingleLine = false;
                options.TimestampFormat = "HH:mm:ss ";
            }))

        // Build and return the Service service.
        .BuildServiceProvider()
        .GetRequiredService<Service>();
}
