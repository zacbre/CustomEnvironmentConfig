using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text;
using CustomEnvironmentConfig.Interfaces;

namespace CustomEnvironmentConfig.Repositories
{
    public class FileVariableSource : IEnvironmentSource
    {
        private readonly Dictionary<string, string> _fileValues = new();
        // One dictionary per file, in the order the files were given.
        private readonly List<Dictionary<string, string>> _valuesByFile = new();
        private readonly char[] _trimChars = [' ', '"', '\''];
        private readonly ConfigurationTypeEnum _configurationType;

        public FileVariableSource()
        {
            _configurationType = ConfigurationTypeEnum.PreferEnvironment;
        }
        public FileVariableSource(ConfigurationTypeEnum configurationType = ConfigurationTypeEnum.PreferEnvironment, string?[]? fileNames = null)
        {
            _configurationType = configurationType;
            
            if (fileNames is null) return;
            
            foreach (var filename in fileNames)
            {
                if (filename is null) continue;
                
                //Each file is read on its own, so a later file can override an earlier one,
                //but a key repeated inside one file still throws an exception
                ReadFile(filename);
            }
            
            Consolidate();
        }
        
        public FileVariableSource(string[]? lines = null, bool allowDuplicates = false)
        {
            if (lines is not null)
            {
                ReadLines(lines, allowDuplicates);
                Consolidate();
            }
        }
        
        private void ReadLines(string[] lines, bool allowDuplicates = false)
        {
            _valuesByFile.Add(new Dictionary<string, string>());
            for (int i = 0; i < lines.Length; i++)
            {
                var (key, val) = ParseKeyValue(lines[i], i);
                if (key is null || val is null)
                {
                    continue;
                }
                
                val = CheckForMultilineJsonBlock(lines, val, ref i);
                
                AddToStore(key, val, allowDuplicates);
            }
        }

        private string CheckForMultilineJsonBlock(string[] lines, string val, ref int i)
        {
            var stringBuilder = new StringBuilder(val);
            if (val.StartsWith("`"))
            {
                while (!lines[i++].EndsWith("`"))
                {
                    stringBuilder.Append(lines[i]);
                }
                i--;
            }
            return stringBuilder.ToString().Trim(['`']);
        }

        private void ReadFile(string fileName)
        {
            if (_configurationType == ConfigurationTypeEnum.FileOnly)
            {
                if (string.IsNullOrEmpty(fileName) || !File.Exists(fileName))
                {
                    throw new FileNotFoundException("The environment file you specified was not found.");
                }
            }

            ReadLines(File.ReadAllLines(fileName));
        }
        
        private (string?, string?) ParseKeyValue(string line, int currentLine)
        {
            if (line.StartsWith("#") || string.IsNullOrEmpty(line))
            {
                return (null, null);
            }

            if (!line.Contains("="))
            {
                throw new Exception($"Cannot locate key or value on line {currentLine}. Please include an '=' to indicate key and value.");
            }

            var equalIndex = line.IndexOf("=", StringComparison.Ordinal);
            var keyName = line.Substring(0, equalIndex).Trim(_trimChars);
            var keyValue = line.Substring(equalIndex + 1, line.Length - equalIndex - 1).Trim(_trimChars);

            return (keyName, keyValue);
        }
       
        private void AddToStore(string keyName, string keyValue, bool allowDuplicates = false)
        {
            var currentFile = _valuesByFile[^1];
            if (currentFile.TryAdd(keyName, keyValue)) return;
            
            if (!allowDuplicates)
                throw new DuplicateNameException($"Duplicate key '{keyName}' detected in environment file.");
            
            currentFile[keyName] = keyValue;
        }

        private void Consolidate()
        {
            // Files are merged in the order they were given, so the last file that has a key wins.
            foreach (var file in _valuesByFile)
            {
                foreach (var (key, value) in file)
                {
                    _fileValues[key] = value;
                }
            }
        }

        public string? Get(string keyName)
        {
            return _fileValues.GetValueOrDefault(keyName);
        }
    }
}