// Copyright (c) Ubisoft. All Rights Reserved.
// Licensed under the Apache 2.0 License. See LICENSE.md in the project root for license information.

using NUnit.Framework;
using Sharpmake.Generators;
using Sharpmake.Generators.VisualStudio;

namespace Sharpmake.UnitTests
{
    [TestFixture]
    public class VcxprojCFileOptionsTests
    {
        private class FakePlatform : ICPlatformAdditionalOptionsVcxproj
        {
            public string Options { get; set; } = "-for-c";
            public string GetAdditionalOptionsForC(IGenerationContext context) => Options;
        }

        [TestCase(".c")]
        [TestCase(".C")]
        public void CFile_GetsPlatformOptionsForC(string extension)
        {
            Assert.That(
                Vcxproj.GetAdditionalOptionsForCFile(extension, isCompileAsCFile: false, new FakePlatform(), null),
                Is.EqualTo("-for-c"));
        }

        [Test]
        public void CppFile_GetsNoOptions()
        {
            Assert.That(
                Vcxproj.GetAdditionalOptionsForCFile(".cpp", isCompileAsCFile: false, new FakePlatform(), null),
                Is.Null);
        }

        [Test]
        public void CppFileCompiledAsC_GetsPlatformOptionsForC()
        {
            Assert.That(
                Vcxproj.GetAdditionalOptionsForCFile(".cc", isCompileAsCFile: true, new FakePlatform(), null),
                Is.EqualTo("-for-c"));
        }

        [Test]
        public void PlatformWithoutHook_GetsNoOptions()
        {
            Assert.That(
                Vcxproj.GetAdditionalOptionsForCFile(".c", isCompileAsCFile: false, null, null),
                Is.Null);
        }

        [Test]
        public void EmptyPlatformOptions_GetsNoOptions()
        {
            Assert.That(
                Vcxproj.GetAdditionalOptionsForCFile(".c", isCompileAsCFile: false, new FakePlatform { Options = "" }, null),
                Is.Null);
        }
    }
}
