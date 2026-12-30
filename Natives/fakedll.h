// This header resembles the ones we got from company
#pragma once

// Only include this header once per c++ file
#include <windows.h>

struct DbCar
{
    int id;
    char manufacturer[32];
    char name[32];
    int price;
    int year;
};

struct DbUser
{
    int userId;
    char username[32];
    char email[64];
};

// Returns a pointer to three items owned by the DLL.
extern "C" const DbCar* APIENTRY GetDataFromDb();

extern "C" int APIENTRY GetDataCount();

// Returns a pointer to all users without their passwords.
extern "C" const DbUser* APIENTRY GetUsers();


// Returns TRUE for correct credentials and sets userId, email, and role. userId will be 0 on failure.
extern "C" BOOL APIENTRY Login(
    const char* username,
    const char* password,
    int* userId,
    const char** email,
    const char** role);
