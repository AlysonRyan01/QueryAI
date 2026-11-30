namespace QueryAI.Infrastructure.Databases.Policies;

internal static class PostgreSqlAllowedFunctions
{
    private static readonly HashSet<string> Names = new(StringComparer.Ordinal)
    {
        "count", "sum", "avg", "min", "max", "string_agg", "array_agg", "json_agg", "jsonb_agg", "json_object_agg",
        "jsonb_object_agg", "bool_and", "bool_or", "every", "bit_and", "bit_or", "stddev", "stddev_pop",
        "stddev_samp", "variance", "var_pop", "var_samp", "corr", "covar_pop", "covar_samp", "percentile_cont",
        "percentile_disc", "mode", "regr_avgx", "regr_avgy", "regr_count", "regr_intercept", "regr_r2", "regr_slope",
        "regr_sxx", "regr_sxy", "regr_syy", "row_number", "rank", "dense_rank", "percent_rank", "cume_dist", "ntile",
        "lag", "lead", "first_value", "last_value", "nth_value", "abs", "ceil", "ceiling", "floor", "round", "trunc",
        "mod", "power", "sqrt", "cbrt", "exp", "ln", "log", "log10", "sign", "div", "pi", "width_bucket", "gcd",
        "lcm", "degrees", "radians", "sin", "cos", "tan", "asin", "acos", "atan", "atan2", "lower", "upper",
        "initcap", "length", "char_length", "character_length", "octet_length", "bit_length", "concat", "concat_ws",
        "substring", "substr", "left", "right", "trim", "btrim", "ltrim", "rtrim", "lpad", "rpad", "replace",
        "translate", "position", "strpos", "split_part", "repeat", "reverse", "starts_with", "ascii", "chr", "md5",
        "format", "regexp_replace", "regexp_match", "regexp_matches", "regexp_split_to_array", "string_to_array",
        "array_to_string", "overlay", "like_escape", "similar_to_escape", "normalize", "to_hex", "quote_literal",
        "now", "date_trunc", "date_part", "extract", "age", "to_char", "to_date", "to_timestamp", "to_number",
        "make_date", "make_time", "make_timestamp", "make_timestamptz", "make_interval", "justify_days",
        "justify_hours", "justify_interval", "timezone", "isfinite", "date_bin", "statement_timestamp",
        "transaction_timestamp", "array_length", "cardinality", "array_position", "array_positions", "array_append",
        "array_prepend", "array_cat", "array_remove", "array_replace", "unnest", "to_json", "to_jsonb",
        "row_to_json", "json_build_object", "jsonb_build_object", "json_build_array", "jsonb_build_array",
        "json_array_length", "jsonb_array_length", "json_extract_path", "json_extract_path_text",
        "jsonb_extract_path", "jsonb_extract_path_text", "json_typeof", "jsonb_typeof", "jsonb_pretty",
        "jsonb_strip_nulls", "json_array_elements", "json_array_elements_text", "jsonb_array_elements",
        "jsonb_array_elements_text", "json_object_keys", "jsonb_object_keys", "num_nulls", "num_nonnulls",
        "pg_typeof",
    };

    public static bool Contains(string name) => Names.Contains(name);
}
