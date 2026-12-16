# BCC4002: Magic value

## What it reports

The rule reports literal values other than `null` and the ignored values, which are `0`, `1` and
`-1` by default. String literals inside a binary expression, such as a comparison or
concatenation, are ignored.

## Why it matters

An unexplained literal hides its meaning and makes policy changes error-prone. A named constant
or enum member documents why the value is used.

## Example

```csharp
if (user.Age >= 18) // BCC4002 on the literal 18
{
    AllowAccess();
}
```

Replace meaningful values with a named constant, for example `MinimumAdultAge`.

## Configuration

The option `bcc.BCC4002.ignored_values` replaces the list of values that are not magic values. It
applies to every literal except strings and `null`:

```ini
[*.cs]
# also accept 2 and 100, and report -1
bcc.BCC4002.ignored_values = 0, 1, 2, 100

# an empty value reports every literal, including 0 and 1
bcc.BCC4002.ignored_values =
```

* A literal is compared by its value, so `0x10` matches `16` and `1_000` matches `1000`.
* A unary minus belongs to the value: `-1` matches only `-1`, not `1`. List a negative value with
  its sign.
