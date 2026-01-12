// -------------------------------------------------------------------------------------------------
// Copyright (c) Ignixa Contributors. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repo root for license information.
// -------------------------------------------------------------------------------------------------

using Ignixa.FhirPath.Validator;
using Ignixa.Specification;
using Ignixa.Specification.Generated;

namespace Tests.Ignixa.FhirPath.Validator.R5;

/// <summary>
/// xUnit fixture for R5 tests that provides shared validator and schema provider instances.
/// </summary>
public class R5TestFixture : IDisposable
{
    /// <summary>
    /// Gets the FhirPath validator configured with R5 schema.
    /// </summary>
    public FhirPathValidator Validator { get; }

    /// <summary>
    /// Gets the R5 schema provider.
    /// </summary>
    public IFhirSchemaProvider SchemaProvider { get; }

    /// <summary>
    /// Initializes a new instance of the R5TestFixture class.
    /// </summary>
    public R5TestFixture()
    {
        SchemaProvider = new R5CoreSchemaProvider();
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
