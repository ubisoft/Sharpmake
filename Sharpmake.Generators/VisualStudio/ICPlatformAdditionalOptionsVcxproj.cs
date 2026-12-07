// Copyright (c) Ubisoft. All Rights Reserved.
// Licensed under the Apache 2.0 License. See LICENSE.md in the project root for license information.

namespace Sharpmake.Generators.VisualStudio
{
    /// <summary>
    /// Optional interface for platforms whose C files need different compiler options than C++ files in a vcxproj.
    /// When implemented, the string returned is written as per-file AdditionalOptions metadata on C files,
    /// replacing the project-wide AdditionalOptions for those files, so it must be the complete option list.
    /// </summary>
    internal interface ICPlatformAdditionalOptionsVcxproj
    {
        string GetAdditionalOptionsForC(IGenerationContext context);
    }
}
