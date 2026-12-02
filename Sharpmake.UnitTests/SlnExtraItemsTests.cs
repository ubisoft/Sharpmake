// Copyright (c) Ubisoft. All Rights Reserved.
// Licensed under the Apache 2.0 License. See LICENSE.md in the project root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Sharpmake.UnitTests
{
    // Solution.ExtraItems keys name solution folders. The folders already declared for the projects
    // must not be declared a second time when the ExtraItems folder chains are written,
    // otherwise Visual Studio shows duplicated ("Name (2)") or empty folders.
    public class SlnExtraItemsTests : GeneratedOutputTestBase
    {
        public SlnExtraItemsTests()
            : base(typeof(SlnExtraItemsProjects.ExtraItemsProject).Namespace)
        {
        }

        private static readonly Regex s_folderRegex = new Regex(
            @"^Project\(""\{2150E333-8FDC-42A3-9474-1A3956D46DE8\}""\) = ""(?<name>[^""]*)"", ""[^""]*"", ""\{(?<guid>[0-9A-Fa-f-]+)\}""\r?\n(?<body>.*?)^EndProject",
            RegexOptions.Multiline | RegexOptions.Singleline | RegexOptions.CultureInvariant);

        private static readonly Regex s_nestedRegex = new Regex(
            @"^\s*\{(?<child>[0-9A-Fa-f-]+)\} = \{(?<parent>[0-9A-Fa-f-]+)\}\s*$",
            RegexOptions.Multiline | RegexOptions.CultureInvariant);

        private string Sln => GeneratedFile("ExtraItemsSolution.sln");

        private class Folder
        {
            public string Name;
            public string Guid;
            public string Body;
        }

        private List<Folder> Folders() => s_folderRegex.Matches(Sln)
            .Select(m => new Folder { Name = m.Groups["name"].Value, Guid = m.Groups["guid"].Value.ToUpperInvariant(), Body = m.Groups["body"].Value })
            .ToList();

        private Dictionary<string, string> NestedParentByChild() => s_nestedRegex.Matches(Sln)
            .ToDictionary(m => m.Groups["child"].Value.ToUpperInvariant(), m => m.Groups["parent"].Value.ToUpperInvariant());

        [Test]
        public void EveryFolderGuidIsDeclaredOnce()
        {
            var duplicated = Folders().GroupBy(f => f.Guid).Where(g => g.Count() > 1).Select(g => $"{g.First().Name} ({g.Key}) x{g.Count()}").ToList();

            Assert.That(duplicated, Is.Empty, "a folder declared twice shows up duplicated or empty in Visual Studio");
        }

        [Test]
        public void ExtraItemsInAnExistingProjectFolder_DoNotRedeclareTheProjectFolders()
        {
            // "Engine" and "Core" are the folders of the project, "Docs" is new
            var folders = Folders();

            Assert.That(folders.Count(f => f.Name == "Engine"), Is.EqualTo(1));
            Assert.That(folders.Count(f => f.Name == "Core"), Is.EqualTo(1));
            Assert.That(folders.Count(f => f.Name == "Docs"), Is.EqualTo(1));
        }

        [Test]
        public void ExtraItemsInAnExistingProjectFolder_AreNestedUnderIt()
        {
            var folders = Folders();
            var nested = NestedParentByChild();

            var core = folders.Single(f => f.Name == "Core");
            var docs = folders.Single(f => f.Name == "Docs");

            Assert.That(nested[docs.Guid], Is.EqualTo(core.Guid));
            Assert.That(docs.Body, Does.Contain("ProjectSection(SolutionItems)"));
            Assert.That(docs.Body, Does.Contain("README.md"));
        }

        [Test]
        public void ExtraItemsInANewFolderChain_DeclareEveryLevelOnceWithItemsOnTheLeaf()
        {
            var folders = Folders();
            var nested = NestedParentByChild();

            var plugins = folders.Single(f => f.Name == "Plugins");
            var myPlugin = folders.Single(f => f.Name == "MyPlugin");
            var root = folders.Single(f => f.Name == "ExtraRoot");

            Assert.That(nested[myPlugin.Guid], Is.EqualTo(plugins.Guid));
            Assert.That(nested[plugins.Guid], Is.EqualTo(root.Guid));
            Assert.That(root.Body, Does.Not.Contain("SolutionItems"), "intermediate folders are bare");
            Assert.That(plugins.Body, Does.Not.Contain("SolutionItems"), "intermediate folders are bare");
            Assert.That(myPlugin.Body, Does.Contain("PluginReadme.md"));
        }

        [Test]
        public void EveryNestedFolderHasADeclaration()
        {
            var guids = new HashSet<string>(Folders().Select(f => f.Guid));

            foreach (var parent in NestedParentByChild().Values.Distinct())
                Assert.That(guids, Does.Contain(parent), "NestedProjects references a folder that is not declared");
        }
    }

    namespace SlnExtraItemsProjects
    {
        [Sharpmake.Generate]
        public class ExtraItemsProject : Project
        {
            public ExtraItemsProject()
            {
                SourceRootPath = Directory.GetCurrentDirectory() + "/[project.Name]";
                AddTargets(new Target(Platform.win64, DevEnv.vs2022, Optimization.Release));
            }

            [Configure]
            public void ConfigureAll(Configuration conf, Target target)
            {
                conf.ProjectPath = Directory.GetCurrentDirectory() + "/[project.Name]";
                conf.Output = Configuration.OutputType.Lib;
                conf.SolutionFolder = "Engine/Core";
            }
        }

        [Sharpmake.Generate]
        public class ExtraItemsSolution : Solution
        {
            public ExtraItemsSolution()
            {
                AddTargets(new Target(Platform.win64, DevEnv.vs2022, Optimization.Release));

                // the leaf is new, its ancestors are the folders of the project
                ExtraItems.Add("Engine/Core/Docs", new Strings(Path.Combine(Directory.GetCurrentDirectory(), "README.md")));

                // the whole chain is new
                ExtraItems.Add("ExtraRoot/Plugins/MyPlugin", new Strings(Path.Combine(Directory.GetCurrentDirectory(), "PluginReadme.md")));
            }

            [Configure]
            public void ConfigureAll(Configuration conf, Target target)
            {
                conf.SolutionPath = Directory.GetCurrentDirectory() + "/[solution.Name]";
                conf.AddProject<ExtraItemsProject>(target);
            }
        }
    }
}
