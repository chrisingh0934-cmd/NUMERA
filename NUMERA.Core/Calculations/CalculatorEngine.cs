using System.Globalization;
using Numera.Core.Formatting;
using Numera.Core.Models;

namespace Numera.Core.Calculations;

/// <summary>
/// Immediate-execution calculator engine. All arithmetic uses System.Decimal (28-29 significant digits).
/// The engine has no UI dependencies and is deterministic, which makes every state transition testable.
/// </summary>
public sealed class CalculatorEngine
{
    public const int MaxInputDigits = 28;

    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    private decimal _displayValue;
    private string _entryBuffer = "0";
    private bool _isEntering;

    private BinaryOperator? _pendingOperator;
    private bool _secondOperandEntered;
    private decimal _accumulator;

    private BinaryOperator? _lastOperator;
    private decimal _lastOperand;

    private string _chainText = string.Empty;
    private string _secondaryText = string.Empty;
    private string? _currentTokenOverride;

    private CalculatorError _error = CalculatorError.None;
    private string _errorMessage = string.Empty;
    private string _errorDetail = string.Empty;

    private decimal _memoryValue;
    private bool _hasMemory;

    private CalculatorDisplayOptions _displayOptions = CalculatorDisplayOptions.Default;

    /// <summary>Raised when a complete calculation is finalized and can be added to history.</summary>
    public event EventHandler<CalculationCompletedEventArgs>? CalculationCompleted;

    public CalculatorDisplayOptions DisplayOptions
    {
        get => _displayOptions;
        set => _displayOptions = (value ?? CalculatorDisplayOptions.Default).Normalize();
    }

    public CalculatorSnapshot Snapshot => BuildSnapshot();

    public void InputDigit(int digit)
    {
        if (digit is < 0 or > 9)
        {
            return;
        }

        if (_error != CalculatorError.None)
        {
            ResetAllInternal();
        }

        char character = (char)('0' + digit);

        if (_isEntering)
        {
            if (_entryBuffer == "0")
            {
                if (digit != 0)
                {
                    _entryBuffer = character.ToString();
                }

                return;
            }

            if (_entryBuffer == "-0")
            {
                if (digit != 0)
                {
                    _entryBuffer = "-" + character;
                }

                return;
            }

            if (CountDigits(_entryBuffer) >= MaxInputDigits)
            {
                return;
            }

            _entryBuffer += character;
            return;
        }

        bool hasPendingOperator = _pendingOperator is not null;
        if (!hasPendingOperator)
        {
            ResetForNewEntry();
        }

        _currentTokenOverride = null;
        _entryBuffer = digit == 0 ? "0" : character.ToString();
        _isEntering = true;
        if (hasPendingOperator)
        {
            _secondOperandEntered = true;
        }
    }

    public void InputDecimalPoint()
    {
        if (_error != CalculatorError.None)
        {
            ResetAllInternal();
        }

        if (_isEntering)
        {
            if (!_entryBuffer.Contains('.'))
            {
                _entryBuffer += ".";
            }

            return;
        }

        bool hasPendingOperator = _pendingOperator is not null;
        if (!hasPendingOperator)
        {
            ResetForNewEntry();
        }

        _currentTokenOverride = null;
        _entryBuffer = "0.";
        _isEntering = true;
        if (hasPendingOperator)
        {
            _secondOperandEntered = true;
        }
    }

    public void ToggleSign()
    {
        if (_error != CalculatorError.None)
        {
            return;
        }

        if (_pendingOperator is not null && !_secondOperandEntered && !_isEntering)
        {
            // Start the second operand with a negative sign. Zero itself is never stored as negative.
            _entryBuffer = "-0";
            _isEntering = true;
            _secondOperandEntered = true;
            _currentTokenOverride = null;
            return;
        }

        if (_isEntering)
        {
            if (_entryBuffer == "-0")
            {
                // Toggling the pending negative sign twice returns to a positive zero placeholder.
                _entryBuffer = "0";
                return;
            }

            if (ParseEntry(_entryBuffer) == 0m)
            {
                return;
            }

            _entryBuffer = _entryBuffer.StartsWith('-') ? _entryBuffer[1..] : "-" + _entryBuffer;
            return;
        }

        if (_displayValue == 0m)
        {
            return;
        }

        string tokenBefore = CurrentToken();
        decimal negated = NormalizeZero(-_displayValue);
        _displayValue = negated;

        if (_pendingOperator is not null)
        {
            _secondOperandEntered = true;
            _currentTokenOverride = NegateToken(tokenBefore);
            return;
        }

        _accumulator = 0m;
        _lastOperator = null;
        _lastOperand = 0m;
        _chainText = string.Empty;
        _secondaryText = string.Empty;
        _currentTokenOverride = null;
        _entryBuffer = "0";
    }

    public void Backspace()
    {
        if (_error != CalculatorError.None)
        {
            ResetAllInternal();
            return;
        }

        if (_isEntering)
        {
            RemoveLastEntryCharacter();
            return;
        }

        if (_pendingOperator is not null && !_secondOperandEntered)
        {
            return;
        }

        if (_pendingOperator is null && _displayValue == 0m && _secondaryText.Length == 0 && _lastOperator is null)
        {
            return;
        }

        decimal value = _pendingOperator is null ? _displayValue : CurrentValue();
        _entryBuffer = NumberFormatter.ToEditableString(value);
        _isEntering = true;
        _currentTokenOverride = null;

        if (_pendingOperator is not null)
        {
            _secondOperandEntered = true;
        }
        else
        {
            ResetRepeatAndExpression();
            _accumulator = 0m;
        }

        RemoveLastEntryCharacter();
    }

    public void ClearEntry()
    {
        if (_error != CalculatorError.None)
        {
            ResetAllInternal();
            return;
        }

        if (_pendingOperator is not null)
        {
            _entryBuffer = "0";
            _isEntering = true;
            _secondOperandEntered = true;
            _currentTokenOverride = null;
            _lastOperator = null;
            _lastOperand = 0m;
            return;
        }

        _displayValue = 0m;
        _entryBuffer = "0";
        _isEntering = false;
        _secondOperandEntered = false;
        _lastOperator = null;
        _lastOperand = 0m;
        _accumulator = 0m;
        _chainText = string.Empty;
        _secondaryText = string.Empty;
        _currentTokenOverride = null;
    }

    public void ClearAll()
    {
        ResetAllInternal();
    }

    public void ApplyOperator(BinaryOperator operation)
    {
        if (_error != CalculatorError.None)
        {
            return;
        }

        if (_pendingOperator is not null && !_secondOperandEntered && !_isEntering)
        {
            // Repeated operator: replace the pending operator without evaluating.
            _pendingOperator = operation;
            _chainText = ReplaceTrailingOperator(_chainText, operation);
            return;
        }

        if (_pendingOperator is null)
        {
            decimal value = CurrentValue();
            string token = CurrentToken();

            _accumulator = value;
            _displayValue = value;
            _entryBuffer = "0";
            _isEntering = false;
            _secondOperandEntered = false;
            _currentTokenOverride = null;
            _lastOperator = null;
            _lastOperand = 0m;
            _secondaryText = string.Empty;
            _pendingOperator = operation;
            _chainText = token + " " + Symbol(operation) + " ";
            return;
        }

        BinaryOperator pending = _pendingOperator.Value;
        decimal right = CurrentValue();
        string rightToken = CurrentToken();
        string expressionPrefix = _chainText + rightToken;

        if (!TryApplyBinary(pending, _accumulator, right, out decimal result, out BinaryOutcome outcome))
        {
            SetError(ToCalculatorError(outcome), expressionPrefix);
            return;
        }

        _displayValue = result;
        _accumulator = result;
        _entryBuffer = "0";
        _isEntering = false;
        _secondOperandEntered = false;
        _currentTokenOverride = null;
        _lastOperator = null;
        _lastOperand = 0m;
        _secondaryText = string.Empty;
        _chainText = expressionPrefix + " " + Symbol(operation) + " ";
        _pendingOperator = operation;
    }

    public void Equals()
    {
        if (_error != CalculatorError.None)
        {
            return;
        }

        if (_pendingOperator is not null)
        {
            BinaryOperator operation = _pendingOperator.Value;
            decimal right;
            string rightToken;
            if (_secondOperandEntered)
            {
                right = CurrentValue();
                rightToken = CurrentToken();
            }
            else
            {
                right = _accumulator;
                rightToken = FormatValue(_accumulator);
            }

            string expression = _chainText + rightToken + " =";
            if (!TryApplyBinary(operation, _accumulator, right, out decimal result, out BinaryOutcome outcome))
            {
                SetError(ToCalculatorError(outcome), expression);
                return;
            }

            _displayValue = result;
            _accumulator = result;
            _entryBuffer = "0";
            _isEntering = false;
            _secondOperandEntered = false;
            _pendingOperator = null;
            _currentTokenOverride = null;
            _chainText = string.Empty;
            _lastOperator = operation;
            _lastOperand = right;
            _secondaryText = expression;
            RaiseCompleted(expression, result);
            return;
        }

        if (_lastOperator is not null)
        {
            BinaryOperator operation = _lastOperator.Value;
            decimal right = _lastOperand;
            string expression = FormatValue(_displayValue) + " " + Symbol(operation) + " " + FormatValue(right) + " =";
            if (!TryApplyBinary(operation, _displayValue, right, out decimal result, out BinaryOutcome outcome))
            {
                SetError(ToCalculatorError(outcome), expression);
                return;
            }

            _displayValue = result;
            _accumulator = result;
            _entryBuffer = "0";
            _isEntering = false;
            _secondOperandEntered = false;
            _currentTokenOverride = null;
            _secondaryText = expression;
            RaiseCompleted(expression, result);
            return;
        }

        if (_isEntering)
        {
            _displayValue = CurrentValue();
            _entryBuffer = "0";
            _isEntering = false;
            _currentTokenOverride = null;
            _secondaryText = string.Empty;
        }
    }

    public void ApplyUnary(UnaryOperation operation)
    {
        if (_error != CalculatorError.None)
        {
            return;
        }

        if (_pendingOperator is not null && !_secondOperandEntered)
        {
            return;
        }

        decimal operand = CurrentValue();
        string token = CurrentToken();
        string expressionToken = UnaryToken(operation, token);

        if (!TryApplyUnary(operation, operand, out decimal result, out UnaryOutcome outcome))
        {
            string errorExpression = _pendingOperator is not null ? _chainText + expressionToken : expressionToken;
            SetError(ToCalculatorError(outcome), errorExpression);
            return;
        }

        if (_pendingOperator is not null)
        {
            _displayValue = result;
            _entryBuffer = "0";
            _isEntering = false;
            _secondOperandEntered = true;
            _currentTokenOverride = expressionToken;
            _lastOperator = null;
            _lastOperand = 0m;
            _secondaryText = string.Empty;
            return;
        }

        _displayValue = result;
        _accumulator = result;
        _entryBuffer = "0";
        _isEntering = false;
        _secondOperandEntered = false;
        _pendingOperator = null;
        _lastOperator = null;
        _lastOperand = 0m;
        _chainText = string.Empty;
        _currentTokenOverride = null;
        _secondaryText = expressionToken + " =";
        RaiseCompleted(_secondaryText, result);
    }

    public void ApplyPercent()
    {
        if (_error != CalculatorError.None)
        {
            return;
        }

        if (_pendingOperator is not null && !_secondOperandEntered)
        {
            return;
        }

        decimal operand = CurrentValue();
        string token = CurrentToken();
        string percentToken = token.EndsWith('%') ? "(" + token + ")%" : token + "%";

        decimal result;
        if (_pendingOperator is BinaryOperator.Add or BinaryOperator.Subtract)
        {
            if (!TryCalculatePercentOf(_accumulator, operand, out result, out BinaryOutcome outcome))
            {
                string errorExpression = _pendingOperator is not null
                    ? _chainText + percentToken
                    : percentToken;
                SetError(ToCalculatorError(outcome), errorExpression);
                return;
            }
        }
        else
        {
            try
            {
                result = operand / 100m;
                if (result == 0m && operand != 0m)
                {
                    string errorExpression = _pendingOperator is not null ? _chainText + token : token;
                    SetError(CalculatorError.Underflow, errorExpression);
                    return;
                }
            }
            catch (OverflowException)
            {
                string errorExpression = _pendingOperator is not null ? _chainText + token : token;
                SetError(CalculatorError.Overflow, errorExpression);
                return;
            }
        }

        result = NormalizeZero(result);

        if (_pendingOperator is not null)
        {
            _displayValue = result;
            _entryBuffer = "0";
            _isEntering = false;
            _secondOperandEntered = true;
            _currentTokenOverride = percentToken;
            _lastOperator = null;
            _lastOperand = 0m;
            _secondaryText = string.Empty;
            return;
        }

        _displayValue = result;
        _accumulator = result;
        _entryBuffer = "0";
        _isEntering = false;
        _secondOperandEntered = false;
        _pendingOperator = null;
        _lastOperator = null;
        _lastOperand = 0m;
        _chainText = string.Empty;
        _currentTokenOverride = null;
        _secondaryText = percentToken + " =";
        RaiseCompleted(_secondaryText, result);
    }

    public void MemoryClear()
    {
        _memoryValue = 0m;
        _hasMemory = false;
    }

    public void MemoryStore()
    {
        if (_error != CalculatorError.None)
        {
            return;
        }

        _memoryValue = PrepareValueForMemory();
        _hasMemory = true;
    }

    public void MemoryAdd()
    {
        if (_error != CalculatorError.None)
        {
            return;
        }

        decimal value = PrepareValueForMemory();
        try
        {
            decimal updated = _hasMemory ? _memoryValue + value : value;
            _memoryValue = NormalizeZero(updated);
            _hasMemory = true;
        }
        catch (OverflowException)
        {
            SetError(CalculatorError.Overflow, BuildCurrentExpressionForError());
        }
    }

    public void MemorySubtract()
    {
        if (_error != CalculatorError.None)
        {
            return;
        }

        decimal value = PrepareValueForMemory();
        try
        {
            decimal updated = _hasMemory ? _memoryValue - value : -value;
            _memoryValue = NormalizeZero(updated);
            _hasMemory = true;
        }
        catch (OverflowException)
        {
            SetError(CalculatorError.Overflow, BuildCurrentExpressionForError());
        }
    }

    public void MemoryRecall()
    {
        if (_error != CalculatorError.None || !_hasMemory)
        {
            return;
        }

        PlaceExternalValue(_memoryValue);
    }

    /// <summary>Restores persisted memory. Zero is a valid stored value and sets <see cref="CalculatorSnapshot.HasMemory"/>.</summary>
    public void RestoreMemory(decimal value)
    {
        _memoryValue = NormalizeZero(value);
        _hasMemory = true;
    }

    /// <summary>Inserts a validated pasted value. A valid paste recovers the calculator from an error state.</summary>
    public void InputPastedValue(decimal value)
    {
        if (_error != CalculatorError.None)
        {
            ResetAllInternal();
        }

        PlaceExternalValue(value);
    }

    /// <summary>Recalls a history result as a fresh value, clearing any pending operation or expression.</summary>
    public void UseHistoryValue(decimal value)
    {
        if (_error != CalculatorError.None)
        {
            ResetAllInternal();
        }

        _displayValue = NormalizeZero(value);
        _entryBuffer = "0";
        _isEntering = false;
        _secondOperandEntered = false;
        _pendingOperator = null;
        _accumulator = 0m;
        _lastOperator = null;
        _lastOperand = 0m;
        _chainText = string.Empty;
        _secondaryText = string.Empty;
        _currentTokenOverride = null;
    }

    private CalculatorSnapshot BuildSnapshot()
    {
        string displayText;
        string clipboardText;
        string rawEntry;
        decimal displayValue;

        if (_error != CalculatorError.None)
        {
            displayText = _errorMessage;
            clipboardText = string.Empty;
            rawEntry = "0";
            displayValue = 0m;
        }
        else
        {
            decimal current = CurrentValue();
            displayValue = current;
            if (_isEntering)
            {
                displayText = NumberFormatter.FormatEntry(_entryBuffer, _displayOptions.UseThousandsSeparator);
                clipboardText = NumberFormatter.FormatEntryForClipboard(_entryBuffer);
                rawEntry = _entryBuffer;
            }
            else
            {
                displayText = FormatValue(current);
                clipboardText = NumberFormatter.FormatForClipboard(current, _displayOptions.Precision);
                rawEntry = NumberFormatter.ToEditableString(current);
            }
        }

        string secondaryText;
        if (_error != CalculatorError.None)
        {
            secondaryText = _secondaryText;
        }
        else if (_pendingOperator is not null)
        {
            secondaryText = (_secondOperandEntered ? _chainText + CurrentToken() : _chainText).TrimEnd();
        }
        else
        {
            secondaryText = _secondaryText;
        }

        return new CalculatorSnapshot
        {
            DisplayText = displayText,
            SecondaryText = secondaryText,
            ClipboardText = clipboardText,
            DisplayValue = displayValue,
            RawEntry = rawEntry,
            IsEntering = _isEntering,
            IsError = _error != CalculatorError.None,
            Error = _error,
            ErrorMessage = _errorMessage,
            ErrorDetail = _errorDetail,
            PendingOperator = _pendingOperator,
            HasMemory = _hasMemory,
            MemoryValue = _memoryValue,
            MemoryText = _hasMemory
                ? NumberFormatter.Format(_memoryValue, _displayOptions.Precision, _displayOptions.UseThousandsSeparator)
                : string.Empty
        };
    }

    private decimal CurrentValue()
    {
        return _isEntering ? ParseEntry(_entryBuffer) : _displayValue;
    }

    private string CurrentToken()
    {
        if (_isEntering)
        {
            return EntryToken();
        }

        return _currentTokenOverride ?? FormatValue(_displayValue);
    }

    private string EntryToken()
    {
        if (_entryBuffer.StartsWith('-') && !ContainsNonZeroDigit(_entryBuffer))
        {
            return "0";
        }

        string text = NumberFormatter.FormatEntry(_entryBuffer, _displayOptions.UseThousandsSeparator);
        return text.EndsWith('.') ? text[..^1] : text;
    }

    private string FormatValue(decimal value)
    {
        return NumberFormatter.Format(value, _displayOptions.Precision, _displayOptions.UseThousandsSeparator);
    }

    private decimal PrepareValueForMemory()
    {
        if (!_isEntering)
        {
            return _displayValue;
        }

        decimal value = ParseEntry(_entryBuffer);
        string token = EntryToken();
        _displayValue = value;
        _entryBuffer = "0";
        _isEntering = false;

        if (_pendingOperator is not null)
        {
            _secondOperandEntered = true;
            _currentTokenOverride = token;
        }
        else
        {
            _currentTokenOverride = null;
        }

        return value;
    }

    private void PlaceExternalValue(decimal value)
    {
        value = NormalizeZero(value);
        string token = FormatValue(value);

        if (_pendingOperator is not null)
        {
            _displayValue = value;
            _entryBuffer = "0";
            _isEntering = false;
            _secondOperandEntered = true;
            _currentTokenOverride = token;
            _lastOperator = null;
            _lastOperand = 0m;
            _secondaryText = string.Empty;
            return;
        }

        _displayValue = value;
        _entryBuffer = "0";
        _isEntering = false;
        _secondOperandEntered = false;
        _pendingOperator = null;
        _accumulator = 0m;
        _lastOperator = null;
        _lastOperand = 0m;
        _chainText = string.Empty;
        _secondaryText = string.Empty;
        _currentTokenOverride = null;
    }

    private void ResetForNewEntry()
    {
        _accumulator = 0m;
        _lastOperator = null;
        _lastOperand = 0m;
        _chainText = string.Empty;
        _secondaryText = string.Empty;
        _currentTokenOverride = null;
        _secondOperandEntered = false;
    }

    private void ResetRepeatAndExpression()
    {
        _lastOperator = null;
        _lastOperand = 0m;
        _chainText = string.Empty;
        _secondaryText = string.Empty;
        _currentTokenOverride = null;
    }

    private void ResetAllInternal()
    {
        _displayValue = 0m;
        _entryBuffer = "0";
        _isEntering = false;
        _pendingOperator = null;
        _secondOperandEntered = false;
        _accumulator = 0m;
        _lastOperator = null;
        _lastOperand = 0m;
        _chainText = string.Empty;
        _secondaryText = string.Empty;
        _currentTokenOverride = null;
        _error = CalculatorError.None;
        _errorMessage = string.Empty;
        _errorDetail = string.Empty;
    }

    private void SetError(CalculatorError error, string expression)
    {
        (_errorMessage, _errorDetail) = DescribeError(error);
        _error = error;
        _secondaryText = expression;
        _displayValue = 0m;
        _entryBuffer = "0";
        _isEntering = false;
        _secondOperandEntered = false;
        _pendingOperator = null;
        _accumulator = 0m;
        _lastOperator = null;
        _lastOperand = 0m;
        _chainText = string.Empty;
        _currentTokenOverride = null;
    }

    private string BuildCurrentExpressionForError()
    {
        if (_pendingOperator is not null)
        {
            return (_secondOperandEntered ? _chainText + CurrentToken() : _chainText).TrimEnd();
        }

        return _secondaryText;
    }

    private void RaiseCompleted(string expression, decimal result)
    {
        CalculationCompleted?.Invoke(this, new CalculationCompletedEventArgs(expression, result));
    }

    private void RemoveLastEntryCharacter()
    {
        if (_entryBuffer.Length <= 1)
        {
            _entryBuffer = "0";
            return;
        }

        _entryBuffer = _entryBuffer[..^1];
        if (_entryBuffer.Length == 0 || _entryBuffer == "-" || _entryBuffer == "-0")
        {
            _entryBuffer = "0";
        }
    }

    private static decimal ParseEntry(string entry)
    {
        if (decimal.TryParse(entry, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, Invariant, out decimal value))
        {
            return NormalizeZero(value);
        }

        return 0m;
    }

    private static decimal NormalizeZero(decimal value)
    {
        return value == 0m ? 0m : value;
    }

    private static int CountDigits(string text)
    {
        int count = 0;
        foreach (char c in text)
        {
            if (c is >= '0' and <= '9')
            {
                count++;
            }
        }

        return count;
    }

    private static bool ContainsNonZeroDigit(string text)
    {
        foreach (char c in text)
        {
            if (c is >= '1' and <= '9')
            {
                return true;
            }
        }

        return false;
    }

    private static string Symbol(BinaryOperator operation)
    {
        return operation switch
        {
            BinaryOperator.Add => "+",
            BinaryOperator.Subtract => "−",
            BinaryOperator.Multiply => "×",
            BinaryOperator.Divide => "÷",
            _ => "?"
        };
    }

    private static string UnaryToken(UnaryOperation operation, string token)
    {
        return operation switch
        {
            UnaryOperation.SquareRoot => "√(" + token + ")",
            UnaryOperation.Square => "(" + token + ")²",
            UnaryOperation.Reciprocal => "1/(" + token + ")",
            _ => token
        };
    }

    private static string NegateToken(string token)
    {
        if (token.StartsWith('-') || token.StartsWith('−'))
        {
            return token[1..];
        }

        return "−" + token;
    }

    private static string ReplaceTrailingOperator(string chainText, BinaryOperator operation)
    {
        string symbol = Symbol(operation);
        if (chainText.Length >= 2 && chainText[^1] == ' ')
        {
            return chainText[..^2] + symbol + " ";
        }

        return chainText + symbol + " ";
    }

    private static bool TryApplyBinary(
        BinaryOperator operation,
        decimal left,
        decimal right,
        out decimal result,
        out BinaryOutcome outcome)
    {
        result = 0m;
        outcome = BinaryOutcome.Success;

        try
        {
            switch (operation)
            {
                case BinaryOperator.Add:
                    result = left + right;
                    break;
                case BinaryOperator.Subtract:
                    result = left - right;
                    break;
                case BinaryOperator.Multiply:
                    result = left * right;
                    if (result == 0m && left != 0m && right != 0m)
                    {
                        outcome = BinaryOutcome.Underflow;
                        return false;
                    }

                    break;
                case BinaryOperator.Divide:
                    if (right == 0m)
                    {
                        outcome = BinaryOutcome.DivisionByZero;
                        return false;
                    }

                    result = left / right;
                    if (result == 0m && left != 0m)
                    {
                        outcome = BinaryOutcome.Underflow;
                        return false;
                    }

                    break;
                default:
                    outcome = BinaryOutcome.Overflow;
                    return false;
            }
        }
        catch (OverflowException)
        {
            outcome = BinaryOutcome.Overflow;
            return false;
        }

        result = NormalizeZero(result);
        return true;
    }

    private static bool TryApplyUnary(
        UnaryOperation operation,
        decimal operand,
        out decimal result,
        out UnaryOutcome outcome)
    {
        result = 0m;
        outcome = UnaryOutcome.Success;

        try
        {
            switch (operation)
            {
                case UnaryOperation.SquareRoot:
                    if (operand < 0m)
                    {
                        outcome = UnaryOutcome.NegativeSquareRoot;
                        return false;
                    }

                    result = DecimalMath.Sqrt(operand);
                    break;
                case UnaryOperation.Square:
                    result = operand * operand;
                    if (result == 0m && operand != 0m)
                    {
                        outcome = UnaryOutcome.Underflow;
                        return false;
                    }

                    break;
                case UnaryOperation.Reciprocal:
                    if (operand == 0m)
                    {
                        outcome = UnaryOutcome.DivisionByZero;
                        return false;
                    }

                    result = 1m / operand;
                    if (result == 0m)
                    {
                        outcome = UnaryOutcome.Underflow;
                        return false;
                    }

                    break;
                default:
                    outcome = UnaryOutcome.Overflow;
                    return false;
            }
        }
        catch (OverflowException)
        {
            outcome = UnaryOutcome.Overflow;
            return false;
        }

        result = NormalizeZero(result);
        return true;
    }

    private static bool TryCalculatePercentOf(
        decimal accumulator,
        decimal operand,
        out decimal result,
        out BinaryOutcome outcome)
    {
        result = 0m;
        outcome = BinaryOutcome.Success;

        try
        {
            decimal portion;
            try
            {
                portion = accumulator * operand / 100m;
            }
            catch (OverflowException)
            {
                // Avoid an intermediate overflow for very large bases and ordinary percentages.
                portion = accumulator * (operand / 100m);
            }

            if (portion == 0m && accumulator != 0m && operand != 0m)
            {
                outcome = BinaryOutcome.Underflow;
                return false;
            }

            result = NormalizeZero(portion);
            return true;
        }
        catch (OverflowException)
        {
            outcome = BinaryOutcome.Overflow;
            return false;
        }
    }

    private static CalculatorError ToCalculatorError(BinaryOutcome outcome)
    {
        return outcome switch
        {
            BinaryOutcome.DivisionByZero => CalculatorError.DivisionByZero,
            BinaryOutcome.Overflow => CalculatorError.Overflow,
            BinaryOutcome.Underflow => CalculatorError.Underflow,
            _ => CalculatorError.InvalidInput
        };
    }

    private static CalculatorError ToCalculatorError(UnaryOutcome outcome)
    {
        return outcome switch
        {
            UnaryOutcome.DivisionByZero => CalculatorError.DivisionByZero,
            UnaryOutcome.NegativeSquareRoot => CalculatorError.NegativeSquareRoot,
            UnaryOutcome.Overflow => CalculatorError.Overflow,
            UnaryOutcome.Underflow => CalculatorError.Underflow,
            _ => CalculatorError.InvalidInput
        };
    }

    private static (string Message, string Detail) DescribeError(CalculatorError error)
    {
        return error switch
        {
            CalculatorError.DivisionByZero => (
                "Cannot divide by zero",
                "Division by zero is not defined. Press Escape or enter a number to continue."),
            CalculatorError.NegativeSquareRoot => (
                "Invalid input",
                "The square root of a negative number is not defined in real numbers. Press Escape or enter a number to continue."),
            CalculatorError.Overflow => (
                "Overflow",
                "The result is too large for NUMERA's 29-digit decimal range. Press Escape or enter a number to continue."),
            CalculatorError.Underflow => (
                "Result too small",
                "The non-zero result is too small for NUMERA's 29-digit decimal range. Press Escape or enter a number to continue."),
            _ => (
                "Invalid input",
                "The input is not valid. Press Escape or enter a number to continue.")
        };
    }
}
