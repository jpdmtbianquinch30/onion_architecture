using AutoMapper;
using OnionArchitecture.Application.DTOs;
using OnionArchitecture.Domain.Entities;

namespace OnionArchitecture.Application.Mappings;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // ---------- Entité -> DTO (lecture) ----------
        // MapFrom : CategoryName vient de la navigation Category (peut être null).
        // Ternaire obligatoire : "?." est interdit dans un arbre d'expression.
        CreateMap<Product, ProductDto>()
            .ForMember(d => d.CategoryName,
                o => o.MapFrom(s => s.Category != null ? s.Category.Name : null));

        CreateMap<Category, CategoryDto>();

        // ---------- DTO -> Entité (écriture) ----------
        // MemberList.Source : on ne valide que les membres de la SOURCE.
        // Id, CreatedAt, UpdatedAt, IsDeleted et les navigations ne sont donc
        // jamais touchés par le mapping (pas besoin de 5 Ignore par mapping).
        CreateMap<CreateProductDto, Product>(MemberList.Source)
            .ForMember(d => d.Name, o => o.MapFrom(s => s.Name.Trim()));

        // Utilisé avec _mapper.Map(dto, entiteExistante) pour le PUT.
        CreateMap<UpdateProductDto, Product>(MemberList.Source)
            .ForMember(d => d.Name, o => o.MapFrom(s => s.Name.Trim()));

        CreateMap<CreateCategoryDto, Category>(MemberList.Source)
            .ForMember(d => d.Name, o => o.MapFrom(s => s.Name.Trim()));
    }
}
