using System.Reflection;
using Deckster.CodeGenerator.Code;
using Deckster.Core.Extensions;

namespace Deckster.CodeGenerator.Generators;

public class TypeScriptTypeGenerator
{
    private readonly HashSet<Type> _processedTypes = new();
    private readonly HashSet<Type> _typesToProcess = new();
    private readonly SourceWriter _source = new();

    public void AddType(Type type)
    {
        if (!_processedTypes.Contains(type) && !_typesToProcess.Contains(type))
        {
            _typesToProcess.Add(type);
        }
    }

    public void GenerateTypes()
    {
        while (_typesToProcess.Count > 0)
        {
            var type = _typesToProcess.First();
            _typesToProcess.Remove(type);

            if (_processedTypes.Contains(type))
            {
                continue;
            }

            ProcessType(type);
            _processedTypes.Add(type);
        }
    }

    private void ProcessType(Type type)
    {
        // Skip primitive types and common .NET types
        if (IsPrimitiveOrKnownType(type))
        {
            return;
        }

        // Handle nullable types
        var underlyingType = Nullable.GetUnderlyingType(type);
        if (underlyingType != null)
        {
            ProcessType(underlyingType);
            return;
        }

        // Handle arrays and collections
        if (type.IsArray)
        {
            ProcessType(type.GetElementType()!);
            return;
        }

        if (type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(List<>) ||
                                    type.GetGenericTypeDefinition() == typeof(IEnumerable<>) ||
                                    type.GetGenericTypeDefinition() == typeof(ICollection<>)))
        {
            ProcessType(type.GetGenericArguments()[0]);
            return;
        }

        // Handle enums
        if (type.IsEnum)
        {
            GenerateEnum(type);
            return;
        }

        // Handle classes and structs
        if (type.IsClass || type.IsValueType)
        {
            GenerateInterface(type);
        }
    }

    private void GenerateEnum(Type type)
    {
        _source.AppendLine($"export enum {GetTypeName(type)} {{");
        using (_source.Indent())
        {
            var names = Enum.GetNames(type);
            var values = Enum.GetValues(type);

            for (int i = 0; i < names.Length; i++)
            {
                var name = names[i];
                var value = Convert.ToInt32(values.GetValue(i));
                _source.AppendLine($"{name} = {value},");
            }
        }
        _source.AppendLine("}");
        _source.AppendLine();
    }

    private void GenerateInterface(Type type)
    {
        var typeName = GetTypeName(type);
        _source.AppendLine($"export interface {typeName} {{");

        using (_source.Indent())
        {
            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && !p.GetIndexParameters().Any());

            foreach (var property in properties)
            {
                var propertyName = property.Name.ToCamelCase();
                var propertyType = GetTypeScriptType(property.PropertyType);
                var optional = IsNullable(property.PropertyType) ? "?" : "";

                _source.AppendLine($"{propertyName}{optional}: {propertyType};");

                // Queue property types for processing
                QueueTypeForProcessing(property.PropertyType);
            }
        }

        _source.AppendLine("}");
        _source.AppendLine();
    }

    private void QueueTypeForProcessing(Type type)
    {
        // Handle nullable types
        var underlyingType = Nullable.GetUnderlyingType(type);
        if (underlyingType != null)
        {
            QueueTypeForProcessing(underlyingType);
            return;
        }

        // Handle arrays
        if (type.IsArray)
        {
            QueueTypeForProcessing(type.GetElementType()!);
            return;
        }

        // Handle generic collections
        if (type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(List<>) ||
                                    type.GetGenericTypeDefinition() == typeof(IEnumerable<>) ||
                                    type.GetGenericTypeDefinition() == typeof(ICollection<>)))
        {
            QueueTypeForProcessing(type.GetGenericArguments()[0]);
            return;
        }

        // Add complex types to the queue
        if (!IsPrimitiveOrKnownType(type) && !_processedTypes.Contains(type) && !_typesToProcess.Contains(type))
        {
            _typesToProcess.Add(type);
        }
    }

    private string GetTypeScriptType(Type type)
    {
        // Handle nullable types
        var underlyingType = Nullable.GetUnderlyingType(type);
        if (underlyingType != null)
        {
            return GetTypeScriptType(underlyingType);
        }

        // Handle arrays
        if (type.IsArray)
        {
            return $"{GetTypeScriptType(type.GetElementType()!)}[]";
        }

        // Handle generic collections
        if (type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(List<>) ||
                                    type.GetGenericTypeDefinition() == typeof(IEnumerable<>) ||
                                    type.GetGenericTypeDefinition() == typeof(ICollection<>)))
        {
            return $"{GetTypeScriptType(type.GetGenericArguments()[0])}[]";
        }

        // Handle dictionaries
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Dictionary<,>))
        {
            var keyType = GetTypeScriptType(type.GetGenericArguments()[0]);
            var valueType = GetTypeScriptType(type.GetGenericArguments()[1]);
            return $"Record<{keyType}, {valueType}>";
        }

        // Primitive type mappings
        if (type == typeof(string)) return "string";
        if (type == typeof(int) || type == typeof(long) || type == typeof(short) ||
            type == typeof(byte) || type == typeof(decimal) || type == typeof(double) ||
            type == typeof(float)) return "number";
        if (type == typeof(bool)) return "boolean";
        if (type == typeof(DateTime) || type == typeof(DateTimeOffset)) return "string"; // ISO date string
        if (type == typeof(Guid)) return "string";
        if (type == typeof(object)) return "any";
        if (type == typeof(void)) return "void";

        // Complex types
        return GetTypeName(type);
    }

    private string GetTypeName(Type type)
    {
        if (type.IsGenericType)
        {
            var backtickIndex = type.Name.IndexOf('`');
            if (backtickIndex > 0)
            {
                return type.Name.Substring(0, backtickIndex);
            }
        }

        return type.Name;
    }

    private bool IsNullable(Type type)
    {
        if (Nullable.GetUnderlyingType(type) != null)
        {
            return true;
        }

        if (!type.IsValueType)
        {
            return true; // Reference types are nullable by default
        }

        return false;
    }

    private bool IsPrimitiveOrKnownType(Type type)
    {
        return type.IsPrimitive ||
               type == typeof(string) ||
               type == typeof(decimal) ||
               type == typeof(DateTime) ||
               type == typeof(DateTimeOffset) ||
               type == typeof(Guid) ||
               type == typeof(object) ||
               type == typeof(void);
    }

    public string GetGeneratedCode()
    {
        return _source.ToString();
    }

    public async Task WriteToAsync(FileInfo file)
    {
        if (file.Directory is { Exists: false })
        {
            file.Directory.Create();
        }

        await using var fileStream = file.Exists ? file.Open(FileMode.Truncate) : file.Open(FileMode.CreateNew);
        await using var writer = new StreamWriter(fileStream);

        await writer.WriteLineAsync("/**");
        await writer.WriteLineAsync(" * Autogenerated by really, really eager small hamsters.");
        await writer.WriteLineAsync(" * Shared type definitions for Deckster game clients.");
        await writer.WriteLineAsync(" */");
        await writer.WriteLineAsync();

        await writer.WriteAsync(_source.ToString());
        await writer.FlushAsync();
    }
}
