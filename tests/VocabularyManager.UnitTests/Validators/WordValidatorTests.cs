using FluentAssertions;
using VocabularyManager.UseCases.DTOs;
using VocabularyManager.UseCases.Validators;

namespace VocabularyManager.UnitTests.Validators
{
    public class WordValidatorTests
    {
        [Fact]
        public void AddWordRequestValidator_ValidContent_ReturnsValid()
        {
            AddWordRequestValidator validator = new AddWordRequestValidator();
            AddWordRequest request = new AddWordRequest { WordContent = "to run" };

            var result = validator.Validate(request);

            result.IsValid.Should().BeTrue();
            result.Errors.Count.Should().Be(0);
        }

        [Fact]
        public void AddWordRequestValidator_EmptyContent_ReturnsInvalid()
        {
            AddWordRequestValidator validator = new AddWordRequestValidator();
            AddWordRequest request = new AddWordRequest { WordContent = string.Empty };

            var result = validator.Validate(request);

            result.IsValid.Should().BeFalse();
            result.Errors.Count.Should().Be(1);
        }

        [Fact]
        public void AddWordRequestValidator_ContentExceedingMaxLength_ReturnsInvalid()
        {
            AddWordRequestValidator validator = new AddWordRequestValidator();
            AddWordRequest request = new AddWordRequest { WordContent = new string('a', 201) };

            var result = validator.Validate(request);

            result.IsValid.Should().BeFalse();
            result.Errors.Count.Should().Be(1);
        }

        [Fact]
        public void AddWordRequestValidator_ContentAtMaxLength_ReturnsValid()
        {
            AddWordRequestValidator validator = new AddWordRequestValidator();
            AddWordRequest request = new AddWordRequest { WordContent = new string('a', 200) };

            var result = validator.Validate(request);

            result.IsValid.Should().BeTrue();
            result.Errors.Count.Should().Be(0);
        }

        [Fact]
        public void UpdateWordRequestValidator_ValidIdAndContent_ReturnsValid()
        {
            UpdateWordRequestValidator validator = new UpdateWordRequestValidator();
            UpdateWordRequest request = new UpdateWordRequest { Id = 1, WordContent = "to run" };

            var result = validator.Validate(request);

            result.IsValid.Should().BeTrue();
            result.Errors.Count.Should().Be(0);
        }

        [Fact]
        public void UpdateWordRequestValidator_ZeroId_ReturnsInvalid()
        {
            UpdateWordRequestValidator validator = new UpdateWordRequestValidator();
            UpdateWordRequest request = new UpdateWordRequest { Id = 0, WordContent = "to run" };

            var result = validator.Validate(request);

            result.IsValid.Should().BeFalse();
            result.Errors.Count.Should().Be(1);
        }
    }
}
