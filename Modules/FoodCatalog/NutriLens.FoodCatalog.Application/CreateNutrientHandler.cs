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
        public async Task AddNutrient(CancellationToken cancellationToken)
        {
            var nutrient = Domain.Nutrients.Nutrient.Create(" vitamin_c ", " Vitamin C ", NutrientCategory.Vitamin, NutrientUnit.Milligram);
            _repository.Add(nutrient);
            var result = await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
