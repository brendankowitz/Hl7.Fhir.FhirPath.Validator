// -------------------------------------------------------------------------------------------------
// Copyright (c) Ignixa Contributors. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repo root for license information.
// -------------------------------------------------------------------------------------------------

using Ignixa.FhirPath.Validator;
using Ignixa.Specification;
using Ignixa.Specification.Generated;

namespace Tests.Ignixa.FhirPath.Validator.R4;

/// <summary>
/// xUnit fixture for R4/R4B tests that provides shared validator and schema provider instances.
/// </summary>
public class R4TestFixture : IDisposable
{
    /// <summary>
    /// Gets the FhirPath validator configured with R4B schema.
    /// </summary>
    public FhirPathValidator Validator { get; }

    /// <summary>
    /// Gets the R4B schema provider.
    /// </summary>
    public IFhirSchemaProvider SchemaProvider { get; }

    /// <summary>
    /// Initializes a new instance of the R4TestFixture class.
    /// </summary>
    public R4TestFixture()
    {
        SchemaProvider = new R4BCoreSchemaProvider();
        Validator = new FhirPathValidator(SchemaProvider);
    }

    /// <summary>
    /// Disposes resources used by the fixture.
    /// </summary>
    public void Dispose()
    {
        GC.SuppressFinalize(this);
    }
}
