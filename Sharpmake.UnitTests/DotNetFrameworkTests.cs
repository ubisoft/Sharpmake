// Copyright (c) Ubisoft. All Rights Reserved.
// Licensed under the Apache 2.0 License. See LICENSE.md in the project root for license information.

using NUnit.Framework;

namespace Sharpmake.UnitTests
{
    [TestFixture]
    public class DotNetFrameworkTests
    {
        [TestCase(DotNetFramework.net8_0, "net8.0")]
        [TestCase(DotNetFramework.net9_0, "net9.0")]
        [TestCase(DotNetFramework.net10_0, "net10.0")]
        [TestCase(DotNetFramework.net11_0, "net11.0")]
        public void NetFrameworkMoniker(DotNetFramework framework, string expected)
        {
            Assert.That(framework.ToVersionString(), Is.EqualTo(expected));
            Assert.That(framework.ToFolderName(), Is.EqualTo(expected));
        }

        [Test]
        public void Net11IsOnlyDotNetCore()
        {
            Assert.That(DotNetFramework.net11_0.IsDotNetCore(), Is.True);
            Assert.That(DotNetFramework.net11_0.IsDotNetFramework(), Is.False);
            Assert.That(DotNetFramework.net11_0.IsDotNetStandard(), Is.False);
        }

        [Test]
        public void SharpmakeRunsOnNet11()
        {
            Assert.That(Assembler.SharpmakeDotNetFramework, Is.EqualTo(DotNetFramework.net11_0));
        }

        // The debug solution targets SharpmakeDotNetFramework, and Visual Studio 2022 cannot load the .NET 11 SDK.
        [Test]
        public void DebugSolutionDefaultsToAVisualStudioThatSupportsNet11()
        {
            Assert.That(DebugProjectGenerator.DefaultDevEnv, Is.EqualTo(DevEnv.vs2026));
        }
    }
}
