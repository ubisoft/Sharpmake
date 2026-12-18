// Copyright (c) Ubisoft. All Rights Reserved.
// Licensed under the Apache 2.0 License. See LICENSE.md in the project root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Sharpmake.Generators;
using Sharpmake.Generators.FastBuild;
using Sharpmake.UnitTests.BffUnityResolverTestUtils;

namespace Sharpmake.UnitTests
{
    [TestFixture]
    public class BffUnityAdditionalSettingsTest : TestProjectBuilder
    {
        private const string AdditionalSetting = ".AdditionalMarker = 'a'";

        private Func<Project.Configuration, IEnumerable<string>> _savedSettings;
        private Bff.IUnityResolver _savedResolver;
        private CapturingBuildContext _generated;

        public BffUnityAdditionalSettingsTest()
            : base(InitType.Cpp, typeof(BffUnityAdditionalSettingsTestProjects.AdditionalSettingsProject).Namespace, ConfigureOrder.New)
        { }

        // The rendered bff is checked by a couple of tests.
        protected override BuildContext.BaseBuildContext CreateBuildContext(bool debugLog, bool writeFiles)
        {
            return _generated = new CapturingBuildContext();
        }

        [SetUp]
        public void TestSetUp()
        {
            // These are static: isolate the test from the others.
            _savedSettings = FastBuildSettings.AdditionalUnitySettings;
            _savedResolver = Bff.UnityResolver;

            FastBuildSettings.AdditionalUnitySettings = null;
            Bff.UnityResolver = new UnityResolverLogger(new Bff.HashUnityResolver());

            Init();
        }

        [TearDown]
        public void TestTearDown()
        {
            FastBuildSettings.AdditionalUnitySettings = _savedSettings;
            Bff.UnityResolver = _savedResolver;

            Builder.Dispose();
            Util.ClearFakeTree();
        }

        [Test]
        public void NoSettings_NothingIsAppended()
        {
            GenerateAndBuildProjects();

            Assert.That(GetConfigurations().Select(conf => conf.LogUnityAdditionalSettings), Has.All.EqualTo(FileGeneratorUtilities.RemoveLineTag));
        }

        [Test]
        public void CallbackReturningNull_NothingIsAppended()
        {
            FastBuildSettings.AdditionalUnitySettings = conf => null;

            GenerateAndBuildProjects();

            Assert.That(GetConfigurations().Select(conf => conf.LogUnityAdditionalSettings), Has.All.EqualTo(FileGeneratorUtilities.RemoveLineTag));
        }

        [Test]
        public void CallbackReturningNoLine_NothingIsAppended()
        {
            FastBuildSettings.AdditionalUnitySettings = conf => [];

            GenerateAndBuildProjects();

            Assert.That(GetConfigurations().Select(conf => conf.LogUnityAdditionalSettings), Has.All.EqualTo(FileGeneratorUtilities.RemoveLineTag));
        }

        [Test]
        public void Callback_LinesAreAppendedInOrder()
        {
            string[] settings = [".First = 1", ".Second = 2", ".Third = 3"];
            FastBuildSettings.AdditionalUnitySettings = conf => settings;

            GenerateAndBuildProjects();

            Assert.That(ReadGeneratedUnitySection().Where(settings.Contains), Is.EqualTo(settings));
        }

        [Test]
        public void Callback_ReceivesEachConfiguration()
        {
            var calls = new List<Project.Configuration>();
            FastBuildSettings.AdditionalUnitySettings = conf =>
            {
                calls.Add(conf);
                return null;
            };

            GenerateAndBuildProjects();

            var project = GetProject<BffUnityAdditionalSettingsTestProjects.AdditionalSettingsProject>();
            Assert.That(calls, Has.Count.EqualTo(3), "once per configuration (Debug, Release, Retail)");
            Assert.That(calls, Is.EquivalentTo(project.Configurations));
            Assert.That(calls.Select(conf => conf.Project), Has.All.SameAs(project));
        }

        [Test]
        public void SameSettingsForAllConfigurations_SharesOneUnity()
        {
            FastBuildSettings.AdditionalUnitySettings = conf => [AdditionalSetting];

            GenerateAndBuildProjects();

            Assert.That(GetConfigurations().Select(conf => conf.LogUnityName).Distinct(), Has.Exactly(1).Items);
        }

        [Test]
        public void DifferentSettingsBetweenConfigurations_SplitsUnities()
        {
            FastBuildSettings.AdditionalUnitySettings = conf => [((Target)conf.Target).Optimization == Optimization.Retail ? ".Mode = 'retail'" : ".Mode = 'dev'"];

            GenerateAndBuildProjects();

            // Debug and Release get the same settings and share a unity, Retail gets its own.
            var confsPerUnity = GetConfigurations().GroupBy(conf => conf.LogUnityName).ToList();
            Assert.That(confsPerUnity, Has.Exactly(2).Items);
            Assert.That(confsPerUnity.ToDictionary(unity => unity.First().LogUnityAdditionalSettings.Trim(), unity => unity.Count()),
                        Is.EqualTo(new Dictionary<string, int> { { ".Mode = 'dev'", 2 }, { ".Mode = 'retail'", 1 } }));
        }

        [Test]
        public void Settings_AreRenderedInsideTheUnitySection()
        {
            FastBuildSettings.AdditionalUnitySettings = conf => [AdditionalSetting];

            GenerateAndBuildProjects();

            Assert.That(ReadGeneratedUnitySection(), Has.One.EqualTo(AdditionalSetting));
        }

        [Test]
        public void NoSettings_LeavesNoStrayLineInTheUnitySection()
        {
            GenerateAndBuildProjects();

            Assert.That(ReadGeneratedUnitySection(), Has.None.Matches<string>(string.IsNullOrWhiteSpace));
            Assert.That(ReadGeneratedUnitySection(), Has.None.Contains(FileGeneratorUtilities.RemoveLineTag));
        }

        private IEnumerable<CommonProjectConfiguration> GetConfigurations()
        {
            return GetProject<BffUnityAdditionalSettingsTestProjects.AdditionalSettingsProject>().Configurations.OfType<CommonProjectConfiguration>();
        }

        // The trimmed lines between the braces of the Unity() section of the project bff.
        private IEnumerable<string> ReadGeneratedUnitySection()
        {
            string bff = _generated.Files.Single(file => file.Key.EndsWith(".bff", StringComparison.OrdinalIgnoreCase)).Value;

            return bff.Split('\n')
                .SkipWhile(line => !line.StartsWith("Unity("))
                .Skip(2) // "Unity( ... )" and "{"
                .TakeWhile(line => !line.StartsWith('}')) // the closing brace is the only one at column 0
                .Select(line => line.Trim());
        }
    }

    namespace BffUnityAdditionalSettingsTestProjects
    {
        // Debug, Release and Retail all have the same unity settings: any difference between the generated unities comes from what the registered callbacks return.
        [Generate]
        public class AdditionalSettingsProject : Project
        {
            public AdditionalSettingsProject() : base(typeof(Target), typeof(CommonProjectConfiguration))
            {
                RootPath = Directory.GetCurrentDirectory();
                SourceRootPath = Directory.GetCurrentDirectory() + "/[project.Name]";
                AddTargets(new Target(Platform.win64, DevEnv.vs2019, Optimization.Debug | Optimization.Release | Optimization.Retail)
                {
                    OutputType = OutputType.Lib,
                    Blob = Blob.FastBuildUnitys,
                    BuildSystem = BuildSystem.FastBuild,
                    Framework = DotNetFramework.net8_0
                });
            }

            [Configure]
            public void ConfigureAll(CommonProjectConfiguration conf, Target target)
            {
                conf.ProjectPath = @"[project.RootPath]\[project.Name]\[target.DevEnv]";
                conf.Name = "[project.Name]_[target.DevEnv]_[target.Optimization]";

                conf.IsFastBuild = true;
            }
        }
    }
}
