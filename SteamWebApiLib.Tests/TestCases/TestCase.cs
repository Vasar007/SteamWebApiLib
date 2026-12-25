using System;
using System.Linq;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace SteamWebApiLib.Tests.TestCases;

/// <summary>
/// One typed row of a source. xUnit lists a row separately only if it can save the row and load it again.
/// The saved form is the position in the source, so a row can hold values that have no text form.
/// </summary>
public sealed class TestCase<TCase> : IXunitSerializable
    where TCase : notnull
{
    private Type _source;
    private Int32 _index;

    public TCase Value { get; private set; }

    public TestCase(TCase value, Type source, Int32 index)
    {
        Value = value;
        _source = source;
        _index = index;
    }

    // xUnit creates an empty case before it calls Deserialize.
    public TestCase()
    {
        Value = default!;
        _source = default!;
    }

    public void Serialize(IXunitSerializationInfo info)
    {
        info.AddValue("Source", _source);
        info.AddValue("Index", _index);
    }

    public void Deserialize(IXunitSerializationInfo info)
    {
        _source = info.GetValue<Type>("Source");
        _index = info.GetValue<Int32>("Index");
        var source = (TestCaseSource<TCase>)Activator.CreateInstance(_source)!;
        Value = source.GetCases().ElementAt(_index);
    }

    public override String ToString()
    {
        return ArgumentFormatter.Format(Value);
    }
}
