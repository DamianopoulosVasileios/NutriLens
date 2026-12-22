using NutriLens.FoodCatalog.Application.Nutrients;
using NutriLens.FoodCatalog.Application.Nutrients.Contracts;
using NutriLens.FoodCatalog.Domain.Nutrients;
using System;
using System.Collections.Generic;
using System.Text;

namespace NutriLens.FoodCatalog.Application
{
    public sealed class CreateNutrientHandler(INutrientRepository repository, IUnitOfWork unitOfWork)
    {
        private readonly INutrientRepository _repository = repository
            ?? throw new ArgumentNullException(nameof(repository));
        private readonly IUnitOfWork _unitOfWork = unitOfWork
            ?? throw new ArgumentNullException(nameof(unitOfWork));

        //public async Task HandleAsync(string code, string name, NutrientCategory category, NutrientUnit canonicalUnit, CancellationToken cancellationToken)
        //{
        //    var nutrient = Nutrient.Create(code, name, category, canonicalUnit);
        //    _repository.Add(nutrient);
        //    await _unitOfWork.SaveChangesAsync(cancellationToken);
        //}

        //TODO only for testing
        public async Task<long> DeleteAllNutrients(CancellationToken cancellationToken)
        {
            _repository.DeleteAll();
            return await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        public async Task<CreateNutrientResult> AddNutrient(CancellationToken cancellationToken)
        {
            try
            {
                var nutrient = Nutrient.Create(" vitamin_d ", " Vitamin D ", NutrientCategory.Vitamin, NutrientUnit.Milligram);
                _repository.Add(nutrient);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                if (nutrient.Id == 0)
                    throw new InvalidOperationException("The saved nutrient has no generated ID.");

                return new NutrientCreated(nutrient.Id);
            }
            catch (NutrientValidationException data)
            {
                return new InvalidNutrientInput(NutrientValidationException.Code, data.Errors);
            }
            catch (DuplicateNutrientCodeException)
            {
                //TODO: Log the exception details here if needed
                return new DuplicateNutrientCode(DuplicateNutrientCodeException.Code);
            }
        }

        public sealed record NutrientCreated(long Id);
        public sealed record InvalidNutrientInput(string Code, IReadOnlyList<NutrientValidationError> Errors);
        public sealed record DuplicateNutrientCode(string Code);
        //TODO move results
        public readonly union CreateNutrientResult(NutrientCreated, InvalidNutrientInput, DuplicateNutrientCode);

        public sealed record NutrientNotFound(string Code = "NUTRIENT_NOT_FOUND");

        public readonly union GetNutrientResult(Nutrient, NutrientNotFound);

        public async Task<GetNutrientResult> GetbyId(long id, CancellationToken cancellationToken)
        {
            var nutrient = await _repository.GetbyId(id, cancellationToken);
            return nutrient ?? new GetNutrientResult(new NutrientNotFound());
        }
    }
}
