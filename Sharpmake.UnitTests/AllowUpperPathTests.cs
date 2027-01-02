// Copyright (c) Ubisoft. All Rights Reserved.
// Licensed under the Apache 2.0 License. See LICENSE.md in the project root for license information.

using System.IO;
using System.Linq;
using NUnit.Framework;
using Sharpmake.UnitTests.AllowUpperPathTestProjects;

namespace Sharpmake.UnitTests
{
    public class AllowUpperPathTests : TestProjectBuilder
    {
        private CapturingBuildContext _context;

        public AllowUpperPathTests()
            : base(InitType.Cpp, typeof(UpperPathExe).Namespace, ConfigureOrder.New)
        {
        }

        protected override BuildContext.BaseBuildContext CreateBuildContext(bool debugLog, bool writeFiles)
        {
            return _context = new CapturingBuildContext();
        }

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            Init();
            GenerateAndBuildProjects();
        }

        // Paths are only converted to lower case on Windows.
        private static string DefaultCase(string path) => Util.IsRunningOnUnix() ? path : path.ToLower();

        private Project.Configuration GetConfiguration<T>() => GetProject<T>().Configurations.Single();

        private string GetVcxproj(string name) => _context.Files.Single(f => Path.GetFileName(f.Key) == name + ".vcxproj").Value;

        [Test]
        public void PathsAreLowerCaseByDefault()
        {
            var conf = GetConfiguration<DefaultPathDll>();

            Assert.That(conf.AllowUpperPath, Is.False);
            Assert.That(conf.ProjectPath, Does.EndWith(DefaultCase(Path.Combine("Generated", "Projects"))));
            Assert.That(conf.TargetPath, Does.EndWith(DefaultCase(Path.Combine("Binaries", "Win64"))));
            Assert.That(conf.IntermediatePath, Does.EndWith(DefaultCase(Path.Combine("Intermediate", "DefaultPathDll"))));
        }

        [Test]
        public void OutputPathsKeepTheirCase()
        {
            var conf = GetConfiguration<UpperPathExe>();
            string binaries = Path.Combine("Binaries", "Win64");

            Assert.That(conf.ProjectPath, Does.EndWith(Path.Combine("Generated", "Projects")));
            Assert.That(conf.TargetPath, Does.EndWith(binaries));
            Assert.That(conf.TargetLibraryPath, Does.EndWith(binaries));
            Assert.That(conf.TargetCopyFilesPath, Does.EndWith(binaries));
            Assert.That(Path.GetDirectoryName(conf.LinkerPdbFilePath), Does.EndWith(binaries));
            Assert.That(conf.IntermediatePath, Does.EndWith(Path.Combine("Intermediate", "UpperPathExe")));
            Assert.That(Path.GetDirectoryName(conf.CompilerPdbFilePath), Does.EndWith(Path.Combine("Intermediate", "UpperPathExe")));
        }

        [Test]
        public void PathsInListsKeepTheirCase()
        {
            var conf = GetConfiguration<UpperPathExe>();

            Assert.That(conf.IncludePaths.Single(), Does.EndWith(Path.Combine("Code", "Public")));
            Assert.That(conf.LibraryPaths.Single(), Does.EndWith(Path.Combine("Extern", "Libs")));
            Assert.That(conf.TargetCopyFiles.Single(), Does.EndWith(Path.Combine("Data", "Config.INI")));

            var copy = conf.EventPostBuildCopies.Single();
            Assert.That(copy.Key, Does.EndWith(Path.Combine("Data", "Readme.TXT")));
            Assert.That(copy.Value, Does.EndWith(Path.Combine("Binaries", "Docs")));
        }

        [Test]
        public void ForwardSlashesAndTrailingSeparatorsAreStillCleanedUp()
        {
            var conf = GetConfiguration<UpperPathExe>();

            Assert.That(conf.LibraryPaths.Single(), Does.Not.EndWith(Path.DirectorySeparatorChar.ToString()));
            if (!Util.IsRunningOnUnix())
                Assert.That(conf.LibraryPaths.Single(), Does.Not.Contain("/"));
        }

        [Test]
        public void GeneratedProjectUsesTheCaseOfTheConfiguration()
        {
            Assert.That(GetVcxproj("upperpathexe"), Does.Contain(@"<OutDir>..\..\Binaries\Win64\</OutDir>"));
            Assert.That(GetVcxproj("upperpathexe"), Does.Contain(@"<IntDir>..\..\Intermediate\UpperPathExe\</IntDir>"));
            Assert.That(GetVcxproj("defaultpathdll"), Does.Contain($@"<OutDir>{DefaultCase(@"..\..\Binaries\Win64\")}</OutDir>"));
        }

        // Both projects output to the same directory, only the casing differs.
        [Test]
        public void DependencyInTheSameDirectoryWithAnotherCaseIsNotCopied()
        {
            if (Util.IsRunningOnUnix())
                Assert.Ignore("Paths with a different casing are different directories.");

            var conf = GetConfiguration<UpperPathExe>();
            var dependency = GetConfiguration<DefaultPathDll>();
            Assert.That(conf.TargetPath, Is.Not.EqualTo(dependency.TargetPath).And.EqualTo(dependency.TargetPath).IgnoreCase);

            Assert.That(conf.ResolvedTargetCopyFiles, Has.None.Contains(dependency.TargetFileFullNameWithExtension));
        }

        [Test]
        public void SolutionPathsKeepTheirCase()
        {
            var conf = GetSolution<UpperPathSolution>().Configurations.Single();

            Assert.That(conf.SolutionPath, Does.EndWith(Path.Combine("Generated", "Solutions")));
            Assert.That(conf.MasterBffDirectory, Does.EndWith(Path.Combine("Generated", "Solutions")));
        }

        [Test]
        public void SolutionPathsAreLowerCaseByDefault()
        {
            var conf = GetSolution<DefaultPathSolution>().Configurations.Single();

            Assert.That(conf.SolutionPath, Does.EndWith(DefaultCase(Path.Combine("Generated", "Solutions"))));
        }

        // This project is created by Sharpmake, next to the solution.
        [Test]
        public void FastBuildAllProjectUsesTheCaseOfTheSolution()
        {
            var solutionConf = GetSolution<UpperPathSolution>().Configurations.Single();
            var fastBuildAll = solutionConf.IncludedProjectInfos.Single(info => info.Project.IsFastBuildAll);

            Assert.That(fastBuildAll.Configuration.ProjectPath, Is.EqualTo(solutionConf.SolutionPath));
        }
    }

    namespace AllowUpperPathTestProjects
    {
        public abstract class PathProject : Project
        {
            protected PathProject()
            {
                SourceRootPath = Directory.GetCurrentDirectory() + "/[project.Name]";
                AddTargets(PathTarget);
            }

            public static Target PathTarget => new Target(Platform.win64, DevEnv.vs2022, Optimization.Release);

            [Configure, ConfigurePriority(-1)]
            public void ConfigurePaths(Configuration conf, Target target)
            {
                conf.ProjectPath = "[project.SharpmakeCsPath]/Generated/Projects";
                conf.TargetPath = "[project.SharpmakeCsPath]/Binaries/Win64";
                conf.IntermediatePath = "[project.SharpmakeCsPath]/Intermediate/[project.Name]";
            }
        }

        [Generate]
        public class DefaultPathDll : PathProject
        {
            [Configure]
            public void ConfigureAll(Configuration conf, Target target)
            {
                conf.Output = Configuration.OutputType.Dll;
            }
        }

        [Generate]
        public class UpperPathExe : PathProject
        {
            [Configure]
            public void ConfigureAll(Configuration conf, Target target)
            {
                conf.AllowUpperPath = true;
                conf.Output = Configuration.OutputType.Exe;
                conf.IncludePaths.Add("Code/Public");
                conf.LibraryPaths.Add("Extern/Libs/");
                conf.TargetCopyFiles.Add("Data/Config.INI");
                conf.EventPostBuildCopies.Add(new System.Collections.Generic.KeyValuePair<string, string>("Data/Readme.TXT", "Binaries/Docs"));
                conf.AddPrivateDependency<DefaultPathDll>(target);
            }
        }

        [Generate]
        public class FastBuildLib : PathProject
        {
            [Configure]
            public void ConfigureAll(Configuration conf, Target target)
            {
                conf.Output = Configuration.OutputType.Lib;
                conf.IsFastBuild = true;
            }
        }

        [Generate]
        public class UpperPathSolution : Solution
        {
            public UpperPathSolution()
            {
                ForceGenerateFastBuildAll = true;
                AddTargets(PathProject.PathTarget);
            }

            [Configure]
            public void ConfigureAll(Configuration conf, Target target)
            {
                conf.AllowUpperPath = true;
                conf.SolutionPath = "[solution.SharpmakeCsPath]/Generated/Solutions";
                conf.AddProject<FastBuildLib>(target);
            }
        }

        [Generate]
        public class DefaultPathSolution : Solution
        {
            public DefaultPathSolution()
            {
                AddTargets(PathProject.PathTarget);
            }

            [Configure]
            public void ConfigureAll(Configuration conf, Target target)
            {
                conf.SolutionPath = "[solution.SharpmakeCsPath]/Generated/Solutions";
                conf.AddProject<UpperPathExe>(target);
            }
        }
    }
}
