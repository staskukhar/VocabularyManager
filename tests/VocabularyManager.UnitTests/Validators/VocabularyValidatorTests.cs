using FluentAssertions;
using VocabularyManager.UseCases.DTOs;
using VocabularyManager.UseCases.Validators;

namespace VocabularyManager.UnitTests.Validators
{
    public class VocabularyValidatorTests
    {
        [Fact]
        public void CreateVocabularyRequestValidator_ValidName_ReturnsValid()
        {
            CreateVocabularyRequestValidator validator = new CreateVocabularyRequestValidator();
            CreateVocabularyRequest request = new CreateVocabularyRequest("some word list", null);

            var result = validator.Validate(request);

            result.IsValid.Should().BeTrue();
            result.Errors.Count.Should().Be(0);
        }

        [Fact]
        public void CreateVocabularyRequestValidator_EmptyName_ReturnsInvalid()
        {
            CreateVocabularyRequestValidator validator = new CreateVocabularyRequestValidator();
            CreateVocabularyRequest request = new CreateVocabularyRequest(string.Empty, null);

            var result = validator.Validate(request);

            result.IsValid.Should().BeFalse();
            result.Errors.Count.Should().Be(1);
        }

        [Fact]
        public void CreateVocabularyRequestValidator_NullName_ReturnsInvalid()
        {
            CreateVocabularyRequestValidator validator = new CreateVocabularyRequestValidator();
            CreateVocabularyRequest request = new CreateVocabularyRequest(null!, null);

            var result = validator.Validate(request);

            result.IsValid.Should().BeFalse();
            result.Errors.Count.Should().Be(1);
        }

        [Fact]
        public void UpdateVocabularyRequestValidator_ValidIdAndName_ReturnsValid()
        {
            UpdateVocabularyRequestValidator validator = new UpdateVocabularyRequestValidator();
            UpdateVocabularyRequest request = new UpdateVocabularyRequest { Id = 1, Name = "updated list" };

            var result = validator.Validate(request);

            result.IsValid.Should().BeTrue();
            result.Errors.Count.Should().Be(0);
        }

        [Fact]
        public void UpdateVocabularyRequestValidator_ZeroId_ReturnsInvalid()
        {
            UpdateVocabularyRequestValidator validator = new UpdateVocabularyRequestValidator();
            UpdateVocabularyRequest request = new UpdateVocabularyRequest { Id = 0, Name = "updated list" };

            var result = validator.Validate(request);

            result.IsValid.Should().BeFalse();
            result.Errors.Count.Should().Be(1);
        }
    }
}
