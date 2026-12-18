// Copyright (c) Ubisoft. All Rights Reserved.
// Licensed under the Apache 2.0 License. See LICENSE.md in the project root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Sharpmake.Generators.FastBuild;
using Sharpmake.UnitTests.BffUnityResolverTestUtils;

namespace Sharpmake.UnitTests
{
    [TestFixture]
    public class BffUnityResolverTest : TestProjectBuilder
    {
        public BffUnityResolverTest()
            : base(InitType.Cpp, typeof(BffUnityResolverTestProjects.SimpleProject).Namespace, ConfigureOrder.New)
        { }

        [SetUp]
        public void TestSetUp()
        {
            Init();
        }

        [TearDown]
        public void TestTearDown()
        {
            Builder.Dispose();
            Util.ClearFakeTree();
        }

        [Test]
        public void FragmentUnityResolver()
        {
            GenerateAndBuildUsingResolver<Bff.FragmentUnityResolver>(DevEnv.vs2017 | DevEnv.vs2019);

            var unityLogNames = GetProjectUnityLogNames();

            var expectedLogNames = new List<string> {
                    "SimpleProject_vs2017_Debug : SimpleProject_vs2017_Debug_Release_unity",   // Debug and Release have the same unity config
                    "SimpleProject_vs2017_Release : SimpleProject_vs2017_Debug_Release_unity",
                    "SimpleProject_vs2017_Retail : SimpleProject_vs2017_Retail_unity",
                    "SimpleProject_vs2019_Debug : SimpleProject_vs2019_Debug_Release_unity",   // vs2019 values follow same pattern (debug == release),
                    "SimpleProject_vs2019_Release : SimpleProject_vs2019_Debug_Release_unity", // but different names because of different conf.FastBuildUnityUseRelativePaths from vs2017.
                    "SimpleProject_vs2019_Retail : SimpleProject_vs2019_Retail_unity",
                };
            Assert.That(unityLogNames, Is.EqualTo(expectedLogNames));
        }

        [Test]
        public void HashUnityResolver()
        {
            GenerateAndBuildUsingResolver<Bff.HashUnityResolver>(DevEnv.vs2017 | DevEnv.vs2019);

            var unityLogNames = GetProjectUnityLogNames();

            var expectedLogNames = new List<string> {
                    "SimpleProject_vs2017_Debug : SimpleProject_unity_E9E04959",   // Debug and Release have the same unity config, so hash is identical.
                    "SimpleProject_vs2017_Release : SimpleProject_unity_E9E04959",
                    "SimpleProject_vs2017_Retail : SimpleProject_unity_607DAFD2",
                    "SimpleProject_vs2019_Debug : SimpleProject_unity_45833F0B",   // vs2019 values follow same pattern (debug == release),
                    "SimpleProject_vs2019_Release : SimpleProject_unity_45833F0B", // but different hash values because of different conf.FastBuildUnityUseRelativePaths from vs2017.
                    "SimpleProject_vs2019_Retail : SimpleProject_unity_FB6101E2",
                };
            Assert.That(unityLogNames, Is.EqualTo(expectedLogNames));
        }

        [Test]
        public void FragmentHashUnityResolver()
        {
            GenerateAndBuildUsingResolver<Bff.FragmentHashUnityResolver>(DevEnv.vs2017 | DevEnv.vs2019);

            var unityLogNames = GetProjectUnityLogNames();

            var expectedLogNames = new List<string> {
                    "SimpleProject_vs2017_Debug : SimpleProject_unity_08CA3A7A",   // Debug and Release have the same unity config, so hash is identical.
                    "SimpleProject_vs2017_Release : SimpleProject_unity_08CA3A7A",
                    "SimpleProject_vs2017_Retail : SimpleProject_unity_2C62C614",
                    "SimpleProject_vs2019_Debug : SimpleProject_unity_63ED6EB4",   // vs2019 values follow same pattern (debug == release),
                    "SimpleProject_vs2019_Release : SimpleProject_unity_63ED6EB4", // but different hash values because of different conf.FastBuildUnityUseRelativePaths from vs2017.
                    "SimpleProject_vs2019_Retail : SimpleProject_unity_D405C80E",
                };
            Assert.That(unityLogNames, Is.EqualTo(expectedLogNames));
        }

        [Test]
        public void FragmentHashUnityResolverOverridingFragmentsValue()
        {
            GenerateAndBuildUsingResolver<VS2017FragmentHashUnityResolver>(DevEnv.vs2017 | DevEnv.vs2019);

            var unityLogNames = GetProjectUnityLogNames();

            // Same names for both DevEnvs, equal to the ones of the default resolver for vs2017.
            var expectedLogNames = new List<string> {
                    "SimpleProject_vs2017_Debug : SimpleProject_unity_08CA3A7A",
                    "SimpleProject_vs2017_Release : SimpleProject_unity_08CA3A7A",
                    "SimpleProject_vs2017_Retail : SimpleProject_unity_2C62C614",
                    "SimpleProject_vs2019_Debug : SimpleProject_unity_08CA3A7A",
                    "SimpleProject_vs2019_Release : SimpleProject_unity_08CA3A7A",
                    "SimpleProject_vs2019_Retail : SimpleProject_unity_2C62C614",
                };
            Assert.That(unityLogNames, Is.EqualTo(expectedLogNames));
        }

        // x64 (unset fragments), x64+APX and arm64 targets: each must get its own unity, and x64 keeps its legacy name
        [TestCase(typeof(Bff.FragmentUnityResolver))]
        [TestCase(typeof(Bff.HashUnityResolver))]
        [TestCase(typeof(Bff.FragmentHashUnityResolver))]
        public void ArchitectureTargets_GetDistinctUnityNames(Type resolverType)
        {
            Bff.UnityResolver = new UnityResolverLogger((Bff.IUnityResolver)Activator.CreateInstance(resolverType));
            GlobalSettings.DefaultDevEnvs = DevEnv.vs2017 | DevEnv.vs2019;
            GenerateAndBuildProjects();

            var project = GetProject<BffUnityResolverTestProjects.ArchitectureProject>();
            Assert.That(project, Is.Not.Null);

            var names = project.Configurations.OfType<CommonProjectConfiguration>().ToDictionary(x => x.Name, x => x.LogUnityName);
            TestContext.Out.WriteLine(string.Join(Environment.NewLine, names.Select(x => x.Key + " : " + x.Value)));

            Assert.That(names.Count, Is.EqualTo(3));
            Assert.That(names.Values.Distinct().Count(), Is.EqualTo(3));
        }

        // The architecture is named when it varies in the project (even x64, to tell it from arm64), followed by the level
        // when it is not Baseline: an explicit Baseline never shows up, like in the target string
        [Test]
        public void FragmentUnityResolver_NamesArchitectureAndNonBaselineLevel()
        {
            Bff.UnityResolver = new UnityResolverLogger(new Bff.FragmentUnityResolver());
            GlobalSettings.DefaultDevEnvs = DevEnv.vs2017 | DevEnv.vs2019;
            GenerateAndBuildProjects();

            var project = GetProject<BffUnityResolverTestProjects.ArchitectureProject>();
            var names = project.Configurations.OfType<CommonProjectConfiguration>().Select(x => x.Name + " : " + x.LogUnityName).OrderBy(x => x).ToList();

            Assert.That(names, Is.EqualTo(new List<string> {
                "ArchitectureProject_Win64 : ArchitectureProject_x64_unity",
                "ArchitectureProject_Win64APX : ArchitectureProject_x64_APX_unity",
                "ArchitectureProject_Win64Armv8 : ArchitectureProject_arm64_unity",
            }));
        }

        // The architecture and the level are left unset on some targets, and explicit on others. Each target has its own unity
        // (different section bucket), and the unity files FastBuild generates are named after the unity: two unities with
        // the same output path and pattern would write the same files.
        [TestCase(typeof(Bff.FragmentUnityResolver))]
        [TestCase(typeof(Bff.HashUnityResolver))]
        [TestCase(typeof(Bff.FragmentHashUnityResolver))]
        public void UnsetArchitectureAndLevelTargets_WriteDistinctUnityFiles(Type resolverType)
        {
            Bff.UnityResolver = new UnityResolverLogger((Bff.IUnityResolver)Activator.CreateInstance(resolverType));
            GlobalSettings.DefaultDevEnvs = DevEnv.vs2017 | DevEnv.vs2019;
            GenerateAndBuildProjects();

            var project = GetProject<BffUnityResolverTestProjects.UnsetFragmentsProject>();
            Assert.That(project, Is.Not.Null);

            var outputs = project.Configurations.OfType<CommonProjectConfiguration>().ToDictionary(x => x.Name, x => x.LogUnityOutput);
            TestContext.Out.WriteLine(string.Join(Environment.NewLine, outputs.Select(x => x.Key + " : " + x.Value)));

            Assert.That(outputs.Count, Is.EqualTo(3));
            Assert.That(outputs.Values.Distinct().Count(), Is.EqualTo(3), "the unities write the same files");
        }

        // An unset architecture or level is the platform's default: it is told apart from the explicit ones as if it was written out
        [Test]
        public void FragmentUnityResolver_NamesUnsetArchitectureAndLevelLikeTheExplicitDefaults()
        {
            Bff.UnityResolver = new UnityResolverLogger(new Bff.FragmentUnityResolver());
            GenerateAndBuildProjects();

            var project = GetProject<BffUnityResolverTestProjects.UnsetFragmentsProject>();
            var names = project.Configurations.OfType<CommonProjectConfiguration>().Select(x => x.Name + " : " + x.LogUnityName).OrderBy(x => x).ToList();

            Assert.That(names, Is.EqualTo(new List<string> {
                "UnsetFragmentsProject_Win64 : UnsetFragmentsProject_x64_unity",
                "UnsetFragmentsProject_Win64APX : UnsetFragmentsProject_x64_APX_unity",
                "UnsetFragmentsProject_Win64Armv8 : UnsetFragmentsProject_arm64_unity",
            }));
        }

        // Only the fragments that vary in a project are named: a project that only has one architecture and level keeps
        // its name, whatever they are
        [Test]
        public void FragmentUnityResolver_DoesNotNameArchitectureAndLevelThatDoNotVary()
        {
            Bff.UnityResolver = new UnityResolverLogger(new Bff.FragmentUnityResolver());
            GenerateAndBuildProjects();

            Assert.That(GetProject<BffUnityResolverTestProjects.ApxOnlyProject>().Configurations.OfType<CommonProjectConfiguration>().Single().LogUnityName,
                Is.EqualTo("ApxOnlyProject_unity"));
            Assert.That(GetProject<BffUnityResolverTestProjects.Arm64OnlyProject>().Configurations.OfType<CommonProjectConfiguration>().Single().LogUnityName,
                Is.EqualTo("Arm64OnlyProject_unity"));
            Assert.That(GetProject<BffUnityResolverTestProjects.UnsetDefaultsProject>().Configurations.OfType<CommonProjectConfiguration>().Single().LogUnityName,
                Is.EqualTo("UnsetDefaultsProject_unity"));
            Assert.That(GetProject<BffUnityResolverTestProjects.ExplicitDefaultsProject>().Configurations.OfType<CommonProjectConfiguration>().Single().LogUnityName,
                Is.EqualTo("ExplicitDefaultsProject_unity"));
        }

        // An explicit default is the same target as an unset one, and must give the same unity name: the hash of a target
        // that sets neither the architecture nor the level also stays what it was before these fragments existed
        [Test]
        public void FragmentHashUnityResolver_ExplicitDefaultsHashLikeUnsetOnes()
        {
            Bff.UnityResolver = new UnityResolverLogger(new Bff.FragmentHashUnityResolver());
            GenerateAndBuildProjects();

            Assert.That(GetProject<BffUnityResolverTestProjects.UnsetDefaultsProject>().Configurations.OfType<CommonProjectConfiguration>().Single().LogUnityName,
                Is.EqualTo("UnsetDefaultsProject_unity_C43C65AA"));
            Assert.That(GetProject<BffUnityResolverTestProjects.ExplicitDefaultsProject>().Configurations.OfType<CommonProjectConfiguration>().Single().LogUnityName,
                Is.EqualTo("ExplicitDefaultsProject_unity_C43C65AA"));
        }

        // The configurations of platforms with different default architectures can share a unity (win64 defaults to x64,
        // macOS has no default): each default is left out of the hash on its own, so the hash does not depend on which
        // configuration comes first, and stays what it was before these fragments existed
        [Test]
        public void FragmentHashUnityResolver_PlatformsWithDifferentDefaultArchitecturesSharingAUnity()
        {
            GenerateAndBuildProjects();
            var project = GetProject<BffUnityResolverTestProjects.UnsetDefaultsProject>();
            var win64 = NewConfiguration(project, Platform.win64, DevEnv.vs2026);
            var mac = NewConfiguration(project, Platform.mac, DevEnv.xcode);

            string winFirst = ResolveSharedUnityName(project, win64, mac);
            string macFirst = ResolveSharedUnityName(project, mac, win64);

            Assert.That(macFirst, Is.EqualTo(winFirst));
            Assert.That(winFirst, Is.EqualTo("UnsetDefaultsProject_unity_7D793AA3"));
        }

        private static CommonProjectConfiguration NewConfiguration(Project project, Platform platform, DevEnv devEnv)
        {
            var conf = new CommonProjectConfiguration();
            conf.Construct(project, new Target(platform, devEnv, Optimization.Release));
            return conf;
        }

        private static string ResolveSharedUnityName(Project project, params Project.Configuration[] configurations)
        {
            var unity = new Bff.Unity();
            var unities = new Dictionary<Bff.Unity, List<Project.Configuration>> { { unity, configurations.ToList() } };

            new Bff.FragmentHashUnityResolver().ResolveUnities(project, string.Empty, ref unities);
            return unity.UnityName;
        }

        protected void GenerateAndBuildUsingResolver<T>(DevEnv devEnv) where T : Bff.IUnityResolver, new()
        {
            Bff.IUnityResolver unityResolver = new T();
            Bff.UnityResolver = new UnityResolverLogger(unityResolver);

            GlobalSettings.DefaultDevEnvs = devEnv;

            GenerateAndBuildProjects();
        }

        protected List<string> GetProjectUnityLogNames()
        {
            var project = GetProject<BffUnityResolverTestProjects.SimpleProject>();
            Assert.That(project, Is.Not.Null);

            var logUnityNames = project.Configurations.OfType<CommonProjectConfiguration>().Select(x => x.Name + " : " + x.LogUnityName).ToList();
            logUnityNames.Sort();
            return logUnityNames;
        }
    }

    namespace BffUnityResolverTestUtils
    {
        public class CommonProjectConfiguration : Project.Configuration
        {
            public string LogUnityName = null;
            public string LogUnityOutput = null; // path and pattern of the unity files
            public string LogUnityAdditionalSettings = null;
        }

        public class UnityResolverLogger : Bff.IUnityResolver
        {
            private Bff.IUnityResolver _unityResolver;

            public UnityResolverLogger(Bff.IUnityResolver resolver)
            {
                _unityResolver = resolver;
            }

            public void ResolveUnities(Project project, string projectPath, ref Dictionary<Bff.Unity, List<Project.Configuration>> unities)
            {
                _unityResolver.ResolveUnities(project, projectPath, ref unities);

                foreach (var unitySection in unities)
                {
                    var unity = unitySection.Key;
                    var unityConfigurations = unitySection.Value;
                    foreach (var conf in unityConfigurations.OfType<CommonProjectConfiguration>())
                    {
                        Assert.That(conf.LogUnityName, Is.Null);
                        Assert.That(unity.UnityName, Is.Not.Null);
                        conf.LogUnityName = unity.UnityName;
                        conf.LogUnityOutput = unity.UnityOutputPath + "/" + unity.UnityOutputPattern;
                        conf.LogUnityAdditionalSettings = unity.AdditionalSettings;
                    }
                }
            }
        }
        public class VS2017FragmentHashUnityResolver : Bff.FragmentHashUnityResolver
        {
            protected override int[] GetFragmentsValue(Project.Configuration conf)
            {
                int[] values = base.GetFragmentsValue(conf);

                FieldInfo[] fragmentFields = conf.Target.GetFragmentFieldInfo();
                for (int i = 0; i < values.Length; ++i)
                {
                    if (fragmentFields[i].FieldType == typeof(DevEnv))
                        values[i] = (int)DevEnv.vs2017;
                }
                return values;
            }
        }

        public static class GlobalSettings
        {
            public static DevEnv DefaultDevEnvs = DevEnv.vs2017 | DevEnv.vs2019;
        }
    }


    namespace BffUnityResolverTestProjects
    {
        [Generate]
        public class ArchitectureProject : Project
        {
            public ArchitectureProject() : base(typeof(Target), typeof(CommonProjectConfiguration))
            {
                RootPath = Directory.GetCurrentDirectory();
                SourceRootPath = Directory.GetCurrentDirectory() + "/[project.Name]";
                AddTargets(new Target(Platform.win64, DevEnv.vs2026, Optimization.Release)
                {
                    Blob = Blob.FastBuildUnitys,
                    BuildSystem = BuildSystem.FastBuild,
                    Framework = DotNetFramework.net8_0,
                    ProcessorArchitecture = ProcessorArchitecture.x64,
                    InstructionSetLevel = InstructionSetLevel.Baseline | InstructionSetLevel.x64_APX
                });
                AddTargets(new Target(Platform.win64, DevEnv.vs2026, Optimization.Release)
                {
                    Blob = Blob.FastBuildUnitys,
                    BuildSystem = BuildSystem.FastBuild,
                    Framework = DotNetFramework.net8_0,
                    ProcessorArchitecture = ProcessorArchitecture.arm64
                });
            }

            [Configure]
            public void ConfigureAll(CommonProjectConfiguration conf, Target target)
            {
                conf.ProjectPath = @"[project.RootPath]\[project.Name]\[target.Platform]";
                conf.Name = "[project.Name]_[target.Platform]";
                conf.IsFastBuild = true;
            }
        }

        // Base of the projects below: each of their targets gets its own unity
        public abstract class UnityArchitectureProject : Project
        {
            protected UnityArchitectureProject() : base(typeof(Target), typeof(CommonProjectConfiguration))
            {
                RootPath = Directory.GetCurrentDirectory();
                SourceRootPath = Directory.GetCurrentDirectory() + "/[project.Name]";
            }

            // The architecture and the level are left unset if 0
            protected static Target NewTarget(ProcessorArchitecture architecture = 0, InstructionSetLevel level = 0)
            {
                var target = new Target(Platform.win64, DevEnv.vs2026, Optimization.Release)
                {
                    Blob = Blob.FastBuildUnitys,
                    BuildSystem = BuildSystem.FastBuild,
                    Framework = DotNetFramework.net8_0,
                };
                if (architecture != 0)
                    target.ProcessorArchitecture = architecture;
                if (level != 0)
                    target.InstructionSetLevel = level;
                return target;
            }

            [Configure]
            public void ConfigureAll(CommonProjectConfiguration conf, Target target)
            {
                conf.ProjectPath = @"[project.RootPath]\[project.Name]";
                conf.Name = "[project.Name]_[target.Platform]";
                conf.IsFastBuild = true;

                // a different section bucket makes a different unity per target
                conf.FastBuildUnitySectionBucket = (byte)(target.ProcessorArchitecture == ProcessorArchitecture.arm64 ? 2 : target.InstructionSetLevel == InstructionSetLevel.x64_APX ? 1 : 0);
            }
        }

        // The architecture and the level are unset on the first target, only the level is set on the second, only the architecture on the third
        [Generate]
        public class UnsetFragmentsProject : UnityArchitectureProject
        {
            public UnsetFragmentsProject()
            {
                AddTargets(NewTarget());
                AddTargets(NewTarget(level: InstructionSetLevel.x64_APX));
                AddTargets(NewTarget(architecture: ProcessorArchitecture.arm64));
            }
        }

        // The only target of these projects is not the default one
        [Generate]
        public class ApxOnlyProject : UnityArchitectureProject
        {
            public ApxOnlyProject() { AddTargets(NewTarget(level: InstructionSetLevel.x64_APX)); }
        }

        [Generate]
        public class Arm64OnlyProject : UnityArchitectureProject
        {
            public Arm64OnlyProject() { AddTargets(NewTarget(architecture: ProcessorArchitecture.arm64)); }
        }

        // The same default target, left unset or written out
        [Generate]
        public class UnsetDefaultsProject : UnityArchitectureProject
        {
            public UnsetDefaultsProject() { AddTargets(NewTarget()); }
        }

        [Generate]
        public class ExplicitDefaultsProject : UnityArchitectureProject
        {
            public ExplicitDefaultsProject() { AddTargets(NewTarget(ProcessorArchitecture.x64, InstructionSetLevel.Baseline)); }
        }

        [Generate]
        public class SimpleProject : Project
        {
            public SimpleProject() : base(typeof(Target), typeof(CommonProjectConfiguration))
            {
                RootPath = Directory.GetCurrentDirectory();
                SourceRootPath = Directory.GetCurrentDirectory() + "/[project.Name]";
                AddTargets(new Target(Platform.win64,
                                      GlobalSettings.DefaultDevEnvs,
                                      Optimization.Debug | Optimization.Release | Optimization.Retail)
                {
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

                // Make Unity configurations:
                // Make a different config content per devenv
                if (target.DevEnv == DevEnv.vs2017)
                    conf.FastBuildUnityUseRelativePaths = false;
                else
                    conf.FastBuildUnityUseRelativePaths = true;

                // For a given devenv version, unity config is identical between debug and release, retail is different
                if (target.Optimization == Optimization.Retail)
                {
                    conf.FastBuildUnityInputIsolateWritableFiles = false;
                    conf.FastBuildUnityInputIsolateWritableFilesLimit = 0;
                }
                else
                {
                    conf.FastBuildUnityInputIsolateWritableFiles = true;
                    conf.FastBuildUnityInputIsolateWritableFilesLimit = 3;
                }
            }
        }
    }
}
