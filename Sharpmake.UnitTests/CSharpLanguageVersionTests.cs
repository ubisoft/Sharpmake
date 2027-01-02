// Copyright (c) Ubisoft. All Rights Reserved.
// Licensed under the Apache 2.0 License. See LICENSE.md in the project root for license information.

using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Sharpmake.UnitTests
{
    [TestFixture]
    public class SharpmakeScriptLanguageVersionTests
    {
        private string _scriptFile;

        [SetUp]
        public void SetUp()
        {
            _scriptFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.sharpmake.cs");
        }

        [TearDown]
        public void TearDown()
        {
            File.Delete(_scriptFile);
        }

        // Union types need both the C# 15 compiler and the types they rely on in the .NET 11 reference assemblies.
        [Test]
        public void ScriptCanUseCSharp15AndNet11()
        {
            File.WriteAllText(_scriptFile, @"
using System.Collections.Generic;

namespace CSharp15Script
{
    public record Cat(string Name);
    public record Dog(string Name);
    public union Pet(Cat, Dog);

    public static class Script
    {
        public static List<int> Values()
        {
            List<int> values = [with(capacity: 8), 1, 2];
            return values;
        }

        public static string NameOf(Pet pet) => pet switch { Cat cat => cat.Name, Dog dog => dog.Name };
    }
}");

            Assert.That(() => new Assembler().BuildAssembly(_scriptFile), Throws.Nothing);
        }

        [Test]
        public void EveryLanguageVersionOptionIsSupportedByTheScriptCompiler([Values] Options.CSharp.LanguageVersion languageVersion)
        {
            Assert.That(() => Assembler.ConvertSharpmakeOptionToLanguageVersion(languageVersion), Throws.Nothing);
        }
    }

    public class CSharpLanguageVersionCsprojTests : CSharpTestProjectBuilder
    {
        private CapturingBuildContext _context;

        public CSharpLanguageVersionCsprojTests()
            : base(typeof(CSharpLanguageVersionTestProjects.CSharp14Project).Namespace)
        {
        }

        protected override BuildContext.BaseBuildContext CreateBuildContext(bool debugLog, bool writeFiles)
        {
            _context = new CapturingBuildContext();
            return _context;
        }

        [TestCase("CSharp14Project", "14.0")]
        [TestCase("CSharp15Project", "15.0")]
        public void CsprojHasTheLanguageVersionAndFramework(string projectName, string expectedLangVersion)
        {
            string csproj = _context.Files.Single(f => Path.GetFileName(f.Key) == projectName + ".csproj").Value;

            Assert.That(csproj, Does.Contain($"<LangVersion>{expectedLangVersion}</LangVersion>"));
            Assert.That(csproj, Does.Contain("<TargetFramework>net11.0</TargetFramework>"));
        }
    }

    namespace CSharpLanguageVersionTestProjects
    {
        public abstract class Net11Project : CSharpProject
        {
            protected Net11Project()
                : base(typeof(Target))
            {
                IsFileNameToLower = false;
                SourceRootPath = Directory.GetCurrentDirectory() + "/[project.Name]";
                AddTargets(new Target(Platform.anycpu, DevEnv.vs2026, Optimization.Debug) { Framework = DotNetFramework.net11_0 });
            }

            protected abstract Options.CSharp.LanguageVersion LanguageVersion { get; }

            [Configure]
            public void ConfigureAll(Configuration conf, Target target)
            {
                conf.Output = Configuration.OutputType.DotNetClassLibrary;
                conf.ProjectFileName = "[project.Name]";
                conf.Options.Add(LanguageVersion);
            }
        }

        [Generate]
        public class CSharp14Project : Net11Project
        {
            protected override Options.CSharp.LanguageVersion LanguageVersion => Options.CSharp.LanguageVersion.CSharp14;
        }

        [Generate]
        public class CSharp15Project : Net11Project
        {
            protected override Options.CSharp.LanguageVersion LanguageVersion => Options.CSharp.LanguageVersion.CSharp15;
        }
    }
}
