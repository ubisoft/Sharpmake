// Copyright (c) Ubisoft. All Rights Reserved.
// Licensed under the Apache 2.0 License. See LICENSE.md in the project root for license information.

using NUnit.Framework;

namespace Sharpmake.UnitTests
{
    [TestFixture]
    public class DebugProjectGeneratorTests
    {
        [Test]
        public void MergeStartArguments_MultithreadedTrue_ReturnsOriginal()
        {
            Assert.That(DebugProjectGenerator.MergeStartArguments("", true), Is.EqualTo(""));
            Assert.That(DebugProjectGenerator.MergeStartArguments("/diagnostics", true), Is.EqualTo("/diagnostics"));
        }

        [Test]
        public void MergeStartArguments_MultithreadedFalse_PrependsArgument()
        {
            Assert.That(DebugProjectGenerator.MergeStartArguments("", false), Is.EqualTo("/multithreaded(false)"));
            Assert.That(DebugProjectGenerator.MergeStartArguments(null, false), Is.EqualTo("/multithreaded(false)"));
            Assert.That(DebugProjectGenerator.MergeStartArguments("/diagnostics", false), Is.EqualTo("/multithreaded(false) /diagnostics"));
        }

        [Test]
        public void MergeStartArguments_MultithreadedFalse_DoesNotDuplicateExplicitArgument()
        {
            Assert.That(DebugProjectGenerator.MergeStartArguments("/multithreaded(true)", false), Is.EqualTo("/multithreaded(true)"));
            Assert.That(DebugProjectGenerator.MergeStartArguments("/MULTITHREADED(false) /diagnostics", false), Is.EqualTo("/MULTITHREADED(false) /diagnostics"));
        }
    }
}
